using UnityEngine.UI;

namespace Gamebox.UI
{
    public static class ThemedButtons
    {
        // As the main button of a window, or as one of the others. The label goes with it.
        public static void SetMain(this Button button, bool main)
        {
            button.image.GetComponent<ThemedImage>().Role = main ? PictureRole.Button : PictureRole.Tile;
            button.GetComponentInChildren<ThemedText>(true).Role = main ? TextRole.Button : TextRole.Tile;
        }
    }
}
