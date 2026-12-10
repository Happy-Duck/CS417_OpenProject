using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using Alyssa;
using Shared;

public class FoodTracker : MonoBehaviour
{
    public bool debug;
    public int[] nigiriTypes = new int[4];
    public int[] sashimiTypes = { 1, 1, 1, 1 };
    public int[] rollTypes = new int[2];

    public Resource rice;
    public Resource nori;
    public Resource salmon;
    public Resource tuna;
    public Resource flounder;
    public Resource eel;

    public int piecesPerFish = 8;

    public int riceLeft;
    public int noriLeft;
    private int[] piecesLeft = new int[4];

    private int[] pieceCost = { 2, 3, 4 };
    private int[] riceCost = { 2, 0, 1 };
    private int[] noriCost = { 0, 0, 1 };

    public void StartNight()
    {
        if (debug) return;

        riceLeft = (int)rice.Value;
        noriLeft = (int)nori.Value;

        Resource[] fish = { salmon, tuna, flounder, eel };
        for (int i = 0; i < fish.Length; i++)
            piecesLeft[i] = (int)fish[i].Value * piecesPerFish;
    }

    public void EndNight()
    {
        foreach (XRGrabInteractable item in FindObjectsByType<XRGrabInteractable>())
            if (IsFood(item) && !OnStack(item)) Destroy(item.gameObject);

        nigiriTypes = new int[4];
        sashimiTypes = new int[4];
        rollTypes = new int[2];
    }

    public bool CanMake(int kind, int fish)
    {
        if (debug) return fish < Dishes(kind).Length && Dishes(kind)[fish] > 0;

        if (kind == 2 && fish > 1) return false;
        return piecesLeft[fish] >= pieceCost[kind] && riceLeft >= riceCost[kind] && noriLeft >= noriCost[kind];
    }

    public bool CanMakeKind(int kind)
    {
        for (int fish = 0; fish < 4; fish++)
            if (CanMake(kind, fish)) return true;
        return false;
    }

    public bool HasFood()
    {
        return CanMakeKind(0) || CanMakeKind(1) || CanMakeKind(2);
    }

    public void Use(int kind, int fish)
    {
        if (debug)
        {
            Dishes(kind)[fish]--;
            return;
        }

        piecesLeft[fish] -= pieceCost[kind];
        riceLeft -= riceCost[kind];
        noriLeft -= noriCost[kind];
    }

    private int[] Dishes(int kind)
    {
        if (kind == 0) return nigiriTypes;
        if (kind == 1) return sashimiTypes;
        return rollTypes;
    }

    private bool IsFood(XRGrabInteractable item)
    {
        return item.GetComponent<Plate>() || item.GetComponent<PlateItem>() || item.GetComponent<Cuttable>()
            || item.GetComponent<RiceBall>() || item.GetComponent<Nori>();
    }

    private bool OnStack(XRGrabInteractable item)
    {
        foreach (ItemStack stack in FindObjectsByType<ItemStack>())
            if (Vector3.Distance(item.transform.position, stack.spawnPoint.position) < stack.takeDistance) return true;
        return false;
    }
}