using UnityEngine;
using Alyssa;

public class FoodButton : MonoBehaviour
{
    public Plate platePrefab;
    public PlateItem[] dishes; // the piece each plate gets filled with
    public Transform[] spots;  // where each plate goes, same order as dishes
    public FoodTracker tracker;

    public void Press()
    {
        // dishes are in fish order, so i is also the fish index in the tracker
        for (int i = 0; i < dishes.Length; i++)
        {
            // if spot has a plate on it, skip
            if (HasPlate(spots[i])) continue;
            SpawnPlate(dishes[i], spots[i]);

            if (dishes[i].dish.category == DishCategory.Nigiri)
            {
                tracker.nigiriTypes[i]++;
                tracker.nigiriTotal++;
            }
            else if (dishes[i].dish.category == DishCategory.Roll)
            {
                tracker.rollTypes[i]++;
                tracker.rollTotal++;
            }
        }
    }

    private bool HasPlate(Transform spot)
    {
        foreach (Collider col in Physics.OverlapSphere(spot.position, 0.2f))
            if (col.GetComponentInParent<Plate>()) return true;
        return false;
    }

    private void SpawnPlate(PlateItem piece, Transform spot)
    {
        Plate plate = Instantiate(platePrefab, spot.position, spot.rotation, spot.parent);
        foreach (Plate.Layout layout in plate.layouts)
        {
            if (layout.category != piece.dish.category) continue;

            int count = Mathf.Min(piece.dish.piecesPerDish, layout.slots.Length);
            for (int i = 0; i < count; i++)
            {
                PlateItem newPiece = Instantiate(piece, layout.slots[i].position, layout.slots[i].rotation, spot.parent);
                newPiece.GetComponent<Rigidbody>().isKinematic = true;
            }
        }
    }
}
