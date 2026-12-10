using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class QueuedCustomer
{
    public CustomerType type;
    public float waitOutside;
    public float waitPostOrder;
    public float tip;
    public Mood startingMood;
    public int irritation;
    public string order;        
    public int orderKind = -1;  // 0 = nigiri, 1 = sashimi, 2 = roll, -1 = nothing
    public int orderFish;       // fish index, same as in FoodTracker

    private static string[] fishNames = { "Salmon", "Tuna", "Flounder", "Eel" };
    private static string[] kindNames = { "Nigiri", "Sashimi", "Roll" };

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
            startingMood = Mood.Good;
            irritation = 0;
        }
        else if (roll < type.goodChance + type.neutralChance)
        {
            startingMood = Mood.Neutral;
            irritation = 3;
        }
        else
        {
            startingMood = Mood.Bad;
            irritation = 5;
        }
    }

    public void PickOrder(FoodTracker food)
    {
        float[] chances = type.orderProbabilities;
        float nigiri = food.CanMakeKind(0) ? chances[0] : 0f;
        float sashimi = food.CanMakeKind(1) ? chances[1] : 0f;
        float rolls = food.CanMakeKind(2) ? chances[2] : 0f;

        float total = nigiri + sashimi + rolls;
        if (total == 0f) return; // nothing they'd order is left

        float pick = Random.value * total;
        if (pick < nigiri) orderKind = 0;
        else if (pick < nigiri + sashimi) orderKind = 1;
        else orderKind = 2;

        List<int> available = new List<int>();
        for (int i = 0; i < fishNames.Length; i++)
            if (food.CanMake(orderKind, i)) available.Add(i);
        orderFish = available[Random.Range(0, available.Count)];

        food.Use(orderKind, orderFish);
        order = fishNames[orderFish] + " " + kindNames[orderKind];
    }
}

public class CustomerSpawner : MonoBehaviour
{
    public CustomerType[] customerTypes;
    public Transform spawnPoint;
    public CallBell bell;
    public Transform[] routeToKitchen;
    public CustomerSeat[] seats;
    public FoodTracker food;
    public Dubloons dubloons;
    [Tooltip("Shared stat, +1 for every customer served.")]
    public Shared.Stat customersServed;
    public Coins singleCoin;
    public Coins coinStack;

    // customer sounds
    public AudioClip orderSound;
    public AudioClip happySound;
    public AudioClip neutralSound;
    public AudioClip annoyedSound;
    public AudioClip angrySound;

    // cost of a plate in dubloons. index: 0 = nigiri, 1 = sashimi, 2 = rolls
    public int[] prices = { 8, 5, 10 };

    public bool nightShift;
    private bool wasNightShift;

    public int maxQueue = 5;
    public float minSpawnInterval = 10f;
    public float maxSpawnInterval = 50f;

    public List<QueuedCustomer> queue = new List<QueuedCustomer>();

    // for the progress board
    public int served;
    public int left;

    // every 3 serves in a row where the mood didn't get worse adds 1 to the streak
    public int comboServes;
    public int comboStreak;
    public int maxComboStreak = 5;
    public int comboBonus = 2; // extra dubloons per streak

    public bool tutorialShown; 

    public Transform bellPopupSpot;
    private Alyssa.TutorialPanel bellError;

    private void Start()
    {
        bell.Rung += OnBellRung;
    }

    private void StartNightShift()
    {
        food.StartNight();
        comboServes = 0;
        comboStreak = 0;

        int startingCustomers = Random.Range(1, 5); // 1 to 3
        for (int i = 0; i < startingCustomers; i++) AddToQueue();

        Invoke(nameof(SpawnLoop), Random.Range(minSpawnInterval, maxSpawnInterval));
    }

    private void EndNightShift()
    {
        CancelInvoke(nameof(SpawnLoop));
        queue.Clear();

        foreach (Customer customer in FindObjectsByType<Customer>()) customer.GoHome();
        food.EndNight();

        foreach (CustomerSeat seat in seats)
        {
            seat.isTaken = false;

            Coins coins = seat.socket.attachTransform.GetComponentInChildren<Coins>();
            if (!coins) continue;
            dubloons.Add(coins.value, coins.tips);
            Destroy(coins.gameObject);
        }
    }

    private void SpawnLoop()
    {
        AddToQueue();
        Invoke(nameof(SpawnLoop), Random.Range(minSpawnInterval, maxSpawnInterval));
    }

    private void Update()
    {
        if (nightShift != wasNightShift)
        {
            wasNightShift = nightShift;
            if (nightShift) StartNightShift();
            else EndNightShift();
        }

        // no food left: everyone in line leaves
        if (!food.HasFood())
        {
            left += queue.Count;
            queue.Clear();
        }

        // patience in line decreases, and if it runs out, the customer leaves
        for (int i = queue.Count - 1; i >= 0; i--)
        {
            queue[i].waitOutside -= Time.deltaTime;
            if (queue[i].waitOutside > 0f) continue;

            PlaySound(queue[i].type.leaveLineSound);
            queue.RemoveAt(i);
            left++;
        }
    }

    private void AddToQueue()
    {
        // no food left; don't spawn anyone
        if (!food.HasFood()) return;

        if (queue.Count >= maxQueue) return;

        CustomerType type = customerTypes[Random.Range(0, customerTypes.Length)];
        queue.Add(new QueuedCustomer(type));
        PlaySound(type.spawnSound);
    }

    private void OnBellRung()
    {
        if (queue.Count == 0) // if no customers in line
        {
            ShowBellError("No customers to call");
            return;
        }

        CustomerSeat seat = System.Array.Find(seats, s => !s.isTaken);
        if (seat == null) // if no seats avail
        {
            ShowBellError("No seats to sit customers");
            return;
        }

        // first in queue picks their order now, from what's available
        QueuedCustomer next = queue[0];
        queue.RemoveAt(0);
        next.PickOrder(food);
        if (next.orderKind == -1) // nothing they'd order is left, so they leave instead
        {
            PlaySound(next.type.leaveLineSound);
            left++;
            return;
        }

        seat.isTaken = true;

        Vector3 position = spawnPoint.position;
        if (Physics.Raycast(position + spawnPoint.up, -spawnPoint.up, out RaycastHit hit, 3f, ~0, QueryTriggerInteraction.Ignore))
            position = hit.point;

        Customer customer = Instantiate(next.type.model, position, spawnPoint.rotation, spawnPoint.parent);
        customer.transform.localScale *= 1.2f;
        customer.waitPostOrder = next.waitPostOrder;
        customer.tip = next.tip;
        customer.mood = next.startingMood;
        customer.startingMood = next.startingMood;
        customer.irritation = next.irritation;
        customer.order = next.order;
        customer.price = prices[next.orderKind];
        customer.spawner = this;
        customer.GoToSeat(routeToKitchen, seat);
    }

    // called when a customer is served; returns the combo bonus in dubloons
    public int AddToCombo(bool moodKept)
    {
        if (!moodKept)
        {
            comboServes = 0;
            comboStreak = 0;
            return 0;
        }

        comboServes++;
        if (comboServes % 3 == 0) comboStreak = Mathf.Min(comboStreak + 1, maxComboStreak);
        return comboStreak * comboBonus;
    }

    private void ShowBellError(string message)
    {
        if (bellError) bellError.Dismiss(true);
        bellError = Alyssa.TutorialPanel.Create("Error", new[] { message }, bellPopupSpot, new Vector3(0f, 0.3f, 0f),
            false, 2.5f, 0.008f, Alyssa.TutorialPanel.PanelStyle.Warning(), null);
    }

    private void PlaySound(AudioClip clip)
    {
        if (clip) AudioSource.PlayClipAtPoint(clip, Camera.main.transform.position);
    }
}
