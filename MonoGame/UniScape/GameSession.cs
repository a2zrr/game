using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using UniScape.Data;
using UniScape.Map;

namespace UniScape
{
    public enum SessionState
    {
        Playing,
        Caught,
        Escaped,
    }

    // Who ended the game, for the message on the game over screen
    public enum CaughtBy
    {
        Nobody,
        GuardSaw,
        GuardTouched,
        Camera,
    }

    // One floor while a game is running: its map plus the guards, cameras and items on it.
    // A floor keeps its state when the student leaves it, so a picked up item stays gone.
    public class FloorState
    {
        public FloorMap Map { get; }
        public List<Guard> Guards { get; } = new List<Guard>();
        public List<SecurityCamera> Cameras { get; } = new List<SecurityCamera>();
        public List<Item> Items { get; } = new List<Item>();

        // The stairs down stay locked until the key of this floor is used on them
        public bool StairsUnlocked { get; set; }

        public bool Visited { get; set; }

        public FloorState(FloorMap map, GameRules rules)
        {
            Map = map;
            foreach (GuardRoute route in map.Guards)
            {
                Guards.Add(new Guard(route, rules.GuardVision, rules.TouchDistance, rules.GuardSpeed));
            }
            foreach (Placement camera in map.Cameras)
            {
                Cameras.Add(new SecurityCamera(camera, rules.CameraVision));
            }
            foreach (Placement item in map.Items)
            {
                Items.Add(Item.Create(item));
            }
        }

        public IEnumerable<Watcher> Watchers => Guards.Cast<Watcher>().Concat(Cameras);
    }

    // The rules of one game, without any drawing or keyboard code, so it can be tested and
    // even played in the console. UniScapeGame feeds it the movement and the time every frame.
    //
    // The student starts on the first floor of game.xml, finds the key, takes the stairs down,
    // finds the key of the ground floor and walks out of the exit doors. Guards and cameras
    // catch them if they stay in a cone too long, and a guard also catches them by touching.
    public class GameSession
    {
        // Points
        public const int CoffeePoints = 100;
        public const int KeyPoints = 250;
        public const int NewFloorPoints = 500;
        public const int EscapePoints = 1000;

        // Escaping before this many seconds gives 10 points for each second left
        public const int TimeBonusSeconds = 180;
        public const int TimeBonusPerSecond = 10;

        // How long a message stays on screen
        public const float MessageSeconds = 2.5f;

        private readonly GameRules _rules;
        private readonly List<string> _events = new List<string>();
        private bool _touchingDoor;

        public List<FloorState> Floors { get; } = new List<FloorState>();
        public int FloorIndex { get; private set; }
        public FloorState Floor => Floors[FloorIndex];

        public Player Player { get; }
        public SessionState State { get; private set; } = SessionState.Playing;
        public CaughtBy CaughtBy { get; private set; } = CaughtBy.Nobody;
        public DateTime StartDate { get; }

        public float Time { get; private set; }
        public int Score { get; private set; }
        public int KeysHeld { get; private set; }
        public float CoffeeLeft { get; private set; }

        public string Message { get; private set; } = "";
        public float MessageLeft { get; private set; }

        // Time of the last floor change, the screen fades in from black after it
        public float FloorChangedAt { get; private set; } = -10f;

        // What happened, in order, for the console version and the tests
        public IReadOnlyList<string> Events => _events;

        // floors are in the order of game.xml, the first one is where the game starts
        public GameSession(GameRules rules, IReadOnlyList<FloorMap> floors, DateTime? startDate = null)
        {
            if (floors.Count == 0)
            {
                throw new ArgumentException("A game needs at least one floor");
            }
            _rules = rules;
            StartDate = startDate ?? DateTime.Now;
            foreach (FloorMap map in floors)
            {
                Floors.Add(new FloorState(map, rules));
            }
            Floor.Visited = true;
            Player = new Player(Floor.Map.PlayerStart, Floor.Map.Obstacles, rules.PlayerSpeed);
            Log($"start on the {Floor.Map.Name}");
            ShowMessage("FIND THE KEY AND GET OUT");
        }

        // Builds the floors listed in game.xml with the maps we have
        public static GameSession New(GameRules rules, DateTime? startDate = null)
        {
            return new GameSession(rules, Building.FromFiles(rules.FloorFiles), startDate);
        }

        public bool IsLastFloor => FloorIndex == Floors.Count - 1;

        // One frame of the game
        public void Update(Vector2 move, float seconds)
        {
            if (State != SessionState.Playing)
            {
                return;
            }

            Time += seconds;
            MessageLeft = MathF.Max(0, MessageLeft - seconds);

            // The coffee wears off
            if (CoffeeLeft > 0)
            {
                CoffeeLeft = MathF.Max(0, CoffeeLeft - seconds);
                Player.SpeedFactor = CoffeeLeft > 0 ? _rules.CoffeeBoostPercent / 100f : 1f;
            }

            Player.Update(move, seconds);

            foreach (Item item in Floor.Items)
            {
                item.TryPickUp(Player.FeetBox, this);
            }

            UseDoors(move);
            if (State != SessionState.Playing)
            {
                return;
            }

            // Guards walk and cameras turn, then they all look for the student
            foreach (Watcher watcher in Floor.Watchers)
            {
                watcher.Update(seconds);
                watcher.Watch(Player.Feet, Floor.Map.WallRectangles, seconds);

                if (watcher.Touches(Player.Feet))
                {
                    GetCaught(CaughtBy.GuardTouched);
                    return;
                }
                if (watcher.HasCaught)
                {
                    GetCaught(watcher is Guard ? CaughtBy.GuardSaw : CaughtBy.Camera);
                    return;
                }
            }
        }

        // Walking into the stairs or the exit doors uses them, if they're open
        private void UseDoors(Vector2 move)
        {
            Rectangle feet = Player.FeetBox;
            feet.Inflate(3, 3); // the doors are solid, so the feet can only get right next to them

            bool atStairs = Floor.Map.Stairs is Rectangle stairs && feet.Intersects(stairs);
            bool atExit = Floor.Map.Exit is Rectangle exit && feet.Intersects(exit);

            // Only once each time the student walks into the door, not every frame they lean on it.
            // Letting go of the keys or stepping away lets them try again.
            if (!(atStairs || atExit) || move == Vector2.Zero)
            {
                _touchingDoor = false;
                return;
            }
            if (_touchingDoor)
            {
                return;
            }
            _touchingDoor = true;

            if (atExit)
            {
                if (KeysHeld == 0)
                {
                    ShowMessage("THE EXIT IS LOCKED - FIND THE KEY");
                    Log("exit locked");
                    return;
                }
                KeysHeld--;
                Escape();
                return;
            }

            if (!IsLastFloor)
            {
                // Stairs going down
                if (!Floor.StairsUnlocked)
                {
                    if (KeysHeld == 0)
                    {
                        ShowMessage("THE STAIRS ARE LOCKED - FIND THE KEY");
                        Log("stairs locked");
                        return;
                    }
                    KeysHeld--;
                    Floor.StairsUnlocked = true;
                    Log("stairs unlocked with the key");
                }
                ChangeFloor(FloorIndex + 1);
            }
            else if (FloorIndex > 0)
            {
                // On the last floor the stairs only go back up
                ChangeFloor(FloorIndex - 1);
            }
        }

        private void ChangeFloor(int index)
        {
            FloorIndex = index;
            Player.MoveTo(Floor.Map.StairsArrival, Floor.Map.Obstacles);
            foreach (Watcher watcher in Floor.Watchers)
            {
                watcher.Calm();
            }
            FloorChangedAt = Time;
            _touchingDoor = false;

            if (!Floor.Visited)
            {
                Floor.Visited = true;
                Score += NewFloorPoints;
            }
            ShowMessage(Floor.Map.Name);
            Log($"took the stairs to the {Floor.Map.Name}");
        }

        public void TakeKey()
        {
            KeysHeld++;
            Score += KeyPoints;
            ShowMessage(IsLastFloor ? "KEY FOUND - NOW THE EXIT" : "KEY FOUND - NOW THE STAIRS");
            Log("picked up the key");
        }

        public void DrinkCoffee()
        {
            CoffeeLeft = _rules.CoffeeSeconds;
            Player.SpeedFactor = _rules.CoffeeBoostPercent / 100f;
            Score += CoffeePoints;
            ShowMessage("COFFEE! FASTER FOR A FEW SECONDS");
            Log("drank the coffee");
        }

        private void Escape()
        {
            State = SessionState.Escaped;
            int secondsLeft = Math.Max(0, TimeBonusSeconds - (int)Time);
            Score += EscapePoints + secondsLeft * TimeBonusPerSecond;
            ShowMessage("YOU ESCAPED!");
            Log($"escaped after {Time:0.0} s with {Score} points");
        }

        private void GetCaught(CaughtBy by)
        {
            State = SessionState.Caught;
            CaughtBy = by;
            ShowMessage("CAUGHT!");
            Log($"caught ({by}) after {Time:0.0} s with {Score} points");
        }

        private void ShowMessage(string text)
        {
            Message = text;
            MessageLeft = MessageSeconds;
        }

        private void Log(string text)
        {
            _events.Add($"[{Time,6:0.00}s] {text}");
        }

        // The game as it goes into the player's profile. A game stopped half way counts as quit.
        public PlayedGame ToPlayedGame()
        {
            return new PlayedGame
            {
                Date = StartDate,
                Score = Score,
                Result = State switch
                {
                    SessionState.Escaped => GameResult.Escaped,
                    SessionState.Caught => GameResult.Caught,
                    _ => GameResult.Quit,
                },
                Floor = Floor.Map.Number,
            };
        }
    }
}
