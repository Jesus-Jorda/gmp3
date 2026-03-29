using UnityEngine;

public class DebugPanel : MonoBehaviour
{
    // Simple debug display
    private void OnGUI()
    {
        GUI.Label(new Rect(10, 10, 300, 100), "AR Scene Running", GUI.skin.box);
    }
}
