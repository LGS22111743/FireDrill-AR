using System.Collections.Generic;
using System.Linq;

namespace FireDrill.Core
{
    /// <summary>
    /// Training scenario for a registered floor (SPEC_MOBILE 4.3, PLAN M4-0). The template scenario.json keeps
    /// everything that is not a place (timings, cues, dialogue nodes, NPC names, personas and actions); the floor map
    /// supplies every place. Rules:
    ///  - building_id = the map's; id stays the template's (app_config.scenario_id).
    ///  - player_spawn and retry_spawn = the instructor's start point; yaw stays the template's.
    ///  - fire.origin_zone = the registered fire zone; fire_at_s and retry_fire_at_s stay.
    ///  - initial_doors: none (the registered door_open of each door applies).
    ///  - door_events: a template event on a door of the template's fire zone is applied to every door of the
    ///    registered fire zone; other template events are dropped and listed in Notes.
    ///  - blocked_edges, tuning_targets: none (they name template places; tuning targets only check fire.json there).
    ///  - tutorial: errand_object = the registered document, return_zone = the start zone.
    ///  - npcs: each template NPC takes the registered NPC with the same id (spawn, home zone). An NPC whose initial
    ///    action is go_elevator needs a registered elevator button.
    /// Issues block training; Notes only inform the instructor.
    /// </summary>
    public sealed class FloorMapScenario
    {
        public Scenario Scenario { get; private set; }
        /// <summary>Map and scenario problems. Training must not start while any is left.</summary>
        public List<FloorMapIssue> Issues { get; } = new List<FloorMapIssue>();
        /// <summary>What the template had and this floor does not use (dropped door events, missing object kinds).</summary>
        public List<string> Notes { get; } = new List<string>();
        public string StartZone { get; private set; }
        /// <summary>Zone holding the errand document, or null.</summary>
        public string ErrandZone { get; private set; }
        public bool Ready => Issues.Count == 0;

        /// <summary>Name the instructor editor gives a new zone ("Room 3" for z_room_3), until the instructor renames it.</summary>
        public static string DefaultZoneName(ZoneType type, string zoneId) =>
            $"{type} {zoneId.Substring(zoneId.LastIndexOf('_') + 1)}";

        public static FloorMapScenario Build(FloorMap map, Scenario template, ZoneGraph templateGraph)
        {
            var r = new FloorMapScenario();
            void Fail(string path, string msg) => r.Issues.Add(new FloorMapIssue(path, msg));

            // Registration steps still to do come first (what the menu shows); a saved map passes the map checks.
            var start = map.Zones.FirstOrDefault(z => z.Spawn != null);
            if (start == null) Fail("$.zones", "no start point (Start tool)");
            r.StartZone = start?.Id;
            var document = map.Objects.FirstOrDefault(o => o.Kind == ObjectKind.Document);
            if (template.Tutorial != null && document == null) Fail("$.objects", "no document for the errand (Objects tool, kind document)");
            r.ErrandZone = document?.Zone;
            string fireZone = string.IsNullOrEmpty(map.Fire.OriginZone) ? null : map.Fire.OriginZone;
            if (fireZone == null) Fail("$.fire.origin_zone", "no fire zone (Fire tool)");
            var mapIssues = FloorMapConverter.Check(map);
            if (fireZone == null) mapIssues.RemoveAll(i => i.Path == "$.fire.origin_zone"); // said above in plain words

            var spawn = start?.Spawn ?? default;
            var s = new Scenario
            {
                SchemaVersion = template.SchemaVersion,
                Id = template.Id,
                BuildingId = map.BuildingId,
                PlayerSpawn = new Scenario.SpawnPoint { Pos = spawn, Yaw = template.PlayerSpawn?.Yaw ?? 0f },
                RetrySpawn = new Scenario.SpawnPoint { Pos = spawn, Yaw = template.RetrySpawn?.Yaw ?? template.PlayerSpawn?.Yaw ?? 0f },
                Fire = new Scenario.FireSetup
                {
                    OriginZone = fireZone,
                    FireAtS = template.Fire?.FireAtS ?? 0f,
                    RetryFireAtS = template.Fire?.RetryFireAtS,
                },
                InitialDoors = new Dictionary<string, bool>(),
                DoorEvents = FireDoorEvents(map, template, templateGraph, fireZone, r.Notes),
                BlockedEdges = new List<string>(),
                Cues = template.Cues?.Select(c => new Scenario.CueAt { Cue = c.Cue, AtS = c.AtS }).ToList(),
                TuningTargets = new List<Scenario.TuningTarget>(),
                TimeoutS = template.TimeoutS,
            };
            if (template.Tutorial != null)
                s.Tutorial = new Scenario.TutorialSetup
                {
                    StartNode = template.Tutorial.StartNode,
                    ErrandObject = document?.Id,
                    ReturnZone = start?.Id,
                    ReturnNode = template.Tutorial.ReturnNode,
                    MaxS = template.Tutorial.MaxS,
                };

            bool hasElevator = map.Objects.Any(o => o.Kind == ObjectKind.ElevatorButton);
            s.Npcs = new List<Scenario.NpcSetup>();
            foreach (var t in template.Npcs ?? new List<Scenario.NpcSetup>())
            {
                var reg = map.Npcs.FirstOrDefault(n => n.Id == t.Id);
                if (reg == null) { Fail("$.npcs", $"no position for {t.Id} ({t.Name}) (NPC tool)"); continue; }
                if (t.InitialAction == NpcAction.GoElevator && !hasElevator)
                    Fail("$.objects", $"{t.Id} ({t.Name}) heads for the elevator: register an elevator_button object");
                s.Npcs.Add(new Scenario.NpcSetup
                {
                    Id = t.Id, Name = t.Name, Persona = t.Persona, InitialAction = t.InitialAction,
                    Spawn = new Vec3(reg.Pos.X, 0f, reg.Pos.Z), HomeZone = reg.Zone,
                });
            }

            if (templateGraph != null)
            {
                var have = new HashSet<ObjectKind>(map.Objects.Select(o => o.Kind));
                var missing = templateGraph.Zones.SelectMany(z => z.Objects ?? new List<BuildingObject>())
                    .Select(o => o.Kind).Distinct().Where(k => !have.Contains(k)).ToList();
                if (missing.Count > 0)
                    r.Notes.Add("objects the demo building has and this floor does not: " +
                                string.Join(", ", missing.Select(k => FireDrillJson.EnumName(k))));
            }

            r.Issues.AddRange(mapIssues);
            r.Scenario = s;
            if (r.Issues.Count == 0) r.Issues.AddRange(FloorMapConverter.CheckScenario(map, s));
            return r;
        }

        static List<Scenario.DoorEvent> FireDoorEvents(FloorMap map, Scenario template, ZoneGraph templateGraph, string fireZone,
                                                       List<string> notes)
        {
            var result = new List<Scenario.DoorEvent>();
            var fireDoors = map.Edges.Where(e => e.Type == EdgeType.Door && (e.From == fireZone || e.To == fireZone)).ToList();
            foreach (var ev in template.DoorEvents ?? new List<Scenario.DoorEvent>())
            {
                var edge = templateGraph?.Edges.FirstOrDefault(e => e.Id == ev.Edge);
                string templateFire = template.Fire?.OriginZone;
                bool onFireRoom = edge != null && edge.Type == EdgeType.Door && (edge.From == templateFire || edge.To == templateFire);
                if (!onFireRoom || fireDoors.Count == 0)
                {
                    notes.Add($"door event {FireDrillJson.EnumName(ev.Action)} at {ev.AtS} s on {ev.Edge} is not used here" +
                              (onFireRoom ? " (the fire zone has no door)" : ""));
                    continue;
                }
                foreach (var d in fireDoors)
                    result.Add(new Scenario.DoorEvent { Edge = d.Id, AtS = ev.AtS, Action = ev.Action });
            }
            return result;
        }
    }
}
