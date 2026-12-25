namespace DK
{
    /// <summary>Per-tile terrain state. Deliberately tiny: rooms are a layer of their own.</summary>
    public enum TileState
    {
        Rock = 0,
        Dug = 1,
        GoldSeam = 2,

        /// <summary>Pays a little for every bout of digging and never runs out.</summary>
        GemSeam = 3,

        /// <summary>Nobody walks on it and everybody shoots over it. Takes a bridge.</summary>
        Water = 4,

        /// <summary>As water, but nothing can be built on it, and a fire trap beside it needs no parts.</summary>
        Lava = 5,

        /// <summary>Rock no pick will go into.</summary>
        Granite = 6,
    }
}
