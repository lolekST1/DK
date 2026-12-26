namespace DK
{
    /// <summary>
    /// What a dug-out tile has been turned into. Rooms are a layer on top of terrain, not a
    /// terrain state — a tile is always <see cref="TileState.Dug"/> before it can hold one.
    /// The numbers reach the floor shader through a texture, so new rooms go at the end.
    /// </summary>
    public enum RoomType
    {
        None = 0,
        DungeonHeart,
        Treasury,
        Lair,
        TrainingRoom,
        Portal,
        HeroGate,
        Hatchery,
        Library,
        Workshop,
        GuardPost,

        /// <summary>Planks over water. The one thing built where there is no floor yet.</summary>
        Bridge,

        /// <summary>Where beaten heroes are kept, see <see cref="DK.Prison"/>.</summary>
        Prison,
    }
}
