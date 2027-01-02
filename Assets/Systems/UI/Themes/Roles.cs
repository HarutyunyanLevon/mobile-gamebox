namespace Gamebox.UI
{
    // What a picture is for. The numbers are in the prefabs: never change one.
    public enum PictureRole
    {
        Panel = 1, Tile = 2, TileOn = 3, Button = 4, Groove = 5, Fill = 6, FillHurry = 7, Check = 8,
        Shade = 9, // behind a window
        Curtain = 10,
        Strip = 11, StripEdge = 12, // a flat bar along an edge of the screen
        Badge = 13,
        Icon = 14, // of one colour: it keeps its own picture
        Backdrop = 15, // of the hub
    }

    // What a text is for and what it stands on.
    public enum TextRole
    {
        Title = 1, Body = 2, Soft = 3, // on a panel
        Tile = 4, TileSoft = 5, TileTitle = 6,
        Button = 7,
        Groove = 8, GrooveSoft = 9,
        Outlined = 10, OutlinedAccent = 11, // over pictures
        Art = 12, ArtSoft = 13, ArtTitle = 14, // on a game's own background
        Toast = 15,
        HubTitle = 16,
    }
}
