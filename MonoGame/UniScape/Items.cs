using Microsoft.Xna.Framework;
using UniScape.Map;

namespace UniScape
{
    // Something lying on the floor that the student picks up by walking over it.
    // Each kind of item does its own thing when it's picked up.
    public abstract class Item
    {
        public Placement Placement { get; }
        public bool Taken { get; private set; }

        protected Item(Placement placement)
        {
            Placement = placement;
        }

        public string Asset => Placement.Asset;

        // The whole image, the feet only have to touch it
        public Rectangle Bounds
        {
            get
            {
                Point size = MapCollisions.SizeOf(Placement.Asset);
                return new Rectangle(Placement.X, Placement.Y, size.X, size.Y);
            }
        }

        // Picks the item up if the feet touch it. True the one time it gets picked up.
        public bool TryPickUp(Rectangle feet, GameSession session)
        {
            if (Taken || !feet.Intersects(Bounds))
            {
                return false;
            }
            Taken = true;
            Apply(session);
            return true;
        }

        protected abstract void Apply(GameSession session);

        // Builds the right kind of item for an <item> of the floor (key or coffee in floor.xsd)
        public static Item Create(Placement placement)
        {
            return placement.Asset switch
            {
                "key" => new Key(placement),
                "coffee" => new Coffee(placement),
                _ => throw new System.ArgumentException($"Unknown item: {placement.Asset}"),
            };
        }
    }

    // Opens the locked door of the floor: the stairs upstairs, the exit downstairs
    public class Key : Item
    {
        public Key(Placement placement) : base(placement) { }

        protected override void Apply(GameSession session)
        {
            session.TakeKey();
        }
    }

    // Makes the student faster for a few seconds (coffeeBoost and coffeeTime in game.xml)
    public class Coffee : Item
    {
        public Coffee(Placement placement) : base(placement) { }

        protected override void Apply(GameSession session)
        {
            session.DrinkCoffee();
        }
    }
}
