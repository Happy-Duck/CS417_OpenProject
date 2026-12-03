using System.Collections.Generic;
using UnityEngine;

// A customer waiting in line. They have no model in the world until the bell calls them in.
[System.Serializable]
public class QueuedCustomer
{
    public CustomerType type;
    public float waitOutside;
    public float waitPostOrder;
    public float tip;
    public string startingMood;
    public int irritation;

    public QueuedCustomer(CustomerType type)
    {
        this.type = type;
        waitOutside = type.waitOutside.Sample();
        waitPostOrder = type.waitPostOrder.Sample();
        tip = Mathf.Max(0f, type.startingTip.Sample());
        tip = Mathf.Round(tip); // round to nearest whole number

        // pick a mood using the type's chances, then set irritation from it
        float roll = Random.value;
        if (roll < type.goodChance)
        {
            startingMood = "good";
            irritation = 0;
        }
        else if (roll < type.goodChance + type.neutralChance)
        {
            startingMood = "neutral";
            irritation = 3;
        }
        else
        {
            startingMood = "bad";
            irritation = 5;
        }
    }
}

public class CustomerSpawner : MonoBehaviour
{
    public CustomerType[] customerTypes;
    public Transform spawnPoint;
    public CallBell bell;
    public Transform[] routeToKitchen;
    public CustomerSeat[] seats;
    public int maxQueue = 5;
    public float minSpawnInterval = 10f;
    public float maxSpawnInterval = 50f;

    public List<QueuedCustomer> queue = new List<QueuedCustomer>();

    private void Start()
    {
        bell.Rung += OnBellRung;

        int startingCustomers = Random.Range(1, 4); // 1 to 3
        for (int i = 0; i < startingCustomers; i++) AddToQueue();

        Invoke(nameof(SpawnLoop), Random.Range(minSpawnInterval, maxSpawnInterval));
    }

    private void SpawnLoop()
    {
        AddToQueue();
        Invoke(nameof(SpawnLoop), Random.Range(minSpawnInterval, maxSpawnInterval));
    }

    private void Update()
    {
        // patience in line decreases, and if it runs out, the customer leaves
        for (int i = queue.Count - 1; i >= 0; i--)
        {
            queue[i].waitOutside -= Time.deltaTime;
            if (queue[i].waitOutside > 0f) continue;

            PlaySound(queue[i].type.leaveLineSound);
            queue.RemoveAt(i);
        }
    }

    private void AddToQueue()
    {
        if (queue.Count >= maxQueue) return;

        CustomerType type = customerTypes[Random.Range(0, customerTypes.Length)];
        queue.Add(new QueuedCustomer(type));
        PlaySound(type.spawnSound);
    }

    private void OnBellRung()
    {
        if (queue.Count == 0) // if no customers in line
        {
            return;
        }

        CustomerSeat seat = System.Array.Find(seats, s => !s.isTaken);
        if (seat == null) // if no seats avail
        {
            return;
        }

        // first in queue gets seated
        QueuedCustomer next = queue[0];
        queue.RemoveAt(0);
        seat.isTaken = true;

        Vector3 position = spawnPoint.position;
        if (Physics.Raycast(position + spawnPoint.up, -spawnPoint.up, out RaycastHit hit, 3f, ~0, QueryTriggerInteraction.Ignore))
            position = hit.point;

        Customer customer = Instantiate(next.type.model, position, spawnPoint.rotation, spawnPoint.parent);
        customer.transform.localScale *= 1.2f;
        customer.waitPostOrder = next.waitPostOrder;
        customer.tip = next.tip;
        customer.mood = next.startingMood;
        customer.irritation = next.irritation;
        customer.GoToSeat(routeToKitchen, seat);
    }

    private void PlaySound(AudioClip clip)
    {
        if (clip) AudioSource.PlayClipAtPoint(clip, spawnPoint.position);
    }
}
