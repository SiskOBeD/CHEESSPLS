using UnityEngine;

public class MinePlacementPlate : MonoBehaviour
{
    public MineCard card;
    public int matrixX;
    public int matrixY;

    void OnMouseUp()
    {
        if (card != null)
            card.OnMinePlaceClick(matrixX, matrixY);
    }
}