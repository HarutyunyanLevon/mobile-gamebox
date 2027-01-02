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
        Notice = 16, // a Badge that calls louder
        Done = 17, Lock = 18, // over a Tile. Text may stand on Lock
        Track = 19, TrackFill = 20, // a Groove that is flat and dark, on a Strip, and what fills it
        Choice = 21, // a Tile on a Groove: the chosen half of a switch
        Spot = 22, SpotFaint = 23, // light and round, behind a dark shape on a Tile
        Unlit = 24, // what is not won yet, on a Panel: it keeps its own picture
        Edge = 25, // around a game's picture on a Tile
        Page = 26, // a window that fills the screen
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
        TilePale = 17, GroovePale = 18, GrooveFaint = 19, // as TileSoft and GrooveSoft, for the two games that have other shades of it in Candy. Also on a Strip
        OutlinedGold = 20, // something for free
        GrooveAccent = 21,
        Warning = 22, Error = 23, // in the log, on a panel
        Strong = 24, // on a panel or a tile, not over a picture there
        ButtonStrong = 25,
        Count = 26, // small, over a picture or a bar on a Tile
    }
}
