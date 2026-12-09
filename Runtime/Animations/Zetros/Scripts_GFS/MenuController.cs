using UnityEngine;

// For toggling the GFS text canvases for each menupanel
public class MenuController : MonoBehaviour
{
    public GameObject[] canvases;

    public void ShowPages(int index)
    {
        for (int i = 0; i < canvases.Length; i++)
        {
            canvases[i].SetActive(i == index);
        }
    }

    public void HideAllCanvases()
    {
        foreach (GameObject canvas in canvases)
        {
            canvas.SetActive(false);
        }
    }
}