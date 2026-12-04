using UnityEngine;

public class ChessBack : MonoBehaviour { 
    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision == null || !collision.TryGetComponent<Plant>(out var plant)) return;
        if (plant.thePlantHealth > 0)
        {
            plant.FlashOnce();
            plant.Recover(50);
            GameAPP.PlaySound(19);
        }
    }
}
