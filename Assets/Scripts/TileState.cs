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
    }
}
