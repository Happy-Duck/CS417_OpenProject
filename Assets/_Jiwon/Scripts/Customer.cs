using System.Collections;
using UnityEngine;

[RequireComponent(typeof(Animator))]
public class Customer : MonoBehaviour
{
    public float walkSpeed = 1.2f;
    public float turnSpeed = 360f; // degrees per second
    public float sitDownDuration = 1.2f;

    // set by CustomerSpawner when this customer is called in
    public float waitPostOrder;
    public float tip;
    public Mood mood;
    public Mood startingMood; // to check if their mood got worse
    public int irritation;
    public string order;
    public int price; // cost of the plate they ordered
    public CustomerSpawner spawner;
    public float sitHipHeight = 0.6f;
    private Vector3 bubbleOffset = new Vector3(0f, 2f, 0f);

    private Animator animator;
    private Alyssa.TutorialPanel orderBubble;
    private CustomerSeat seat;
    private bool seated;
    private bool served;
    private Alyssa.Plate servedPlate;
    private Alyssa.Plate checkedPlate; 
    private Alyssa.DishData checkedDish;

    private static string[] wrongOrderLines =
    {
        "This isn't what I ordered! I ordered {0}!",
        "I think I ordered {0}, not this...",
        "Hey... Um... I think this is the wrong order.... Sorry...",
        "I'm allergic to this! I ordered {0}!",
        "Ew, what is this?",
        "I think this is for someone else. I ordered {0}.",
        "Can you use your brain? I didn't order this!",
        "Bro, you're trolling me right? I didn't get this!",
        "Is this for me? Are you sure? I ordered {0}!",
        "Did the chef fall asleep? I asked for {0}!",
    };

    private void Awake()
    {
        animator = GetComponent<Animator>();
        animator.applyRootMotion = false;
    }

    public void GoToSeat(Transform[] route, CustomerSeat seat)
    {
        this.seat = seat;
        StartCoroutine(WalkAndSit(route, seat));
    }

    private void Update()
    {
        // once seated, wait for a finished plate in the socket in front of them
        if (!seated || served) return;
        if (!seat.socket.hasSelection)
        {
            checkedPlate = null;
            return;
        }

        Alyssa.Plate plate = seat.socket.firstInteractableSelected.transform.GetComponent<Alyssa.Plate>();

        if (plate == checkedPlate && plate.Dish == checkedDish) return;
        checkedPlate = plate;
        checkedDish = plate.Dish;

        // set once the plate is complete
        if (plate.Dish == null)
        {
            Complain("Hey! This isn't a full plate!");
            return;
        }
        if (!plate.Dish.name.StartsWith(order))
        {
            string line = wrongOrderLines[Random.Range(0, wrongOrderLines.Length)];
            Complain(string.Format(line, order));
            return;
        }

        served = true;
        servedPlate = plate;
        orderBubble.Dismiss();
        PlaySound(spawner.happySound);
        seat.socket.GetComponent<Alyssa.ParticleBurst>().Play();
        CancelInvoke();
        Invoke(nameof(Leave), 1.5f);
    }

    public void GoHome()
    {
        CancelInvoke();
        if (served) Leave();
        else Destroy(gameObject);
    }

    private void Leave()
    {
        if (servedPlate != null) Destroy(servedPlate.gameObject);
        seat.isTaken = false;
        spawner.served++;
        if (spawner.customersServed != null) Shared.StatManager.Add(spawner.customersServed, 1);

        int tipAmount = Mathf.Max(0, (int)tip - irritation);
        int combo = spawner.AddToCombo(mood == startingMood);
        int payment = price + tipAmount + combo;

        string dish = order.Substring(order.LastIndexOf(' ') + 1);
        string breakdown = "+" + price + " " + dish;
        if (tipAmount > 0) breakdown += "\n+" + tipAmount + " Tip";
        if (combo > 0) breakdown += "\n+" + combo + " Combo";

        Coins prefab = payment <= 8 ? spawner.singleCoin : spawner.coinStack;
        Transform spot = seat.socket.attachTransform;
        Coins coins = Instantiate(prefab, spot.position, spot.rotation, spot);
        coins.value = payment;
        coins.breakdown = breakdown;
        coins.tips = tipAmount;
        coins.dubloons = spawner.dubloons;

        Destroy(gameObject);
    }

    private IEnumerator WalkAndSit(Transform[] route, CustomerSeat seat)
    {
        animator.SetBool("Walking", true);
        foreach (Transform point in route) yield return WalkTo(point);
        foreach (Transform point in seat.approachPoints) yield return WalkTo(point);
        animator.SetBool("Walking", false);
        yield return SitDown(seat.transform);
    }

    private IEnumerator WalkTo(Transform target)
    {
        // compare a small distance instead of exact equality to avoid deadlock
        while (Vector3.Distance(transform.position, target.position) > 0.01f)
        {
            TurnTowards(target.position - transform.position);
            transform.position = Vector3.MoveTowards(transform.position, target.position, walkSpeed * Time.deltaTime);
            yield return null;
        }
    }

    private IEnumerator SitDown(Transform seat)
    {
        // turn to face the seat
        while (Quaternion.Angle(transform.rotation, FlatRotation(seat.forward)) > 1f)
        {
            TurnTowards(seat.forward);
            yield return null;
        }

        animator.SetTrigger("Sit");

        // slide onto the seat over time, so the animation doesn't have to be perfect
        Vector3 startPos = transform.position;
        // a bigger model sits with its hips higher, so lower it by the extra amount
        Vector3 seatPos = seat.position - Vector3.up * sitHipHeight * (transform.localScale.y - 1f);
        Quaternion startRot = transform.rotation;
        for (float t = 0f; t < 1f; t += Time.deltaTime / sitDownDuration)
        {
            float eased = Mathf.SmoothStep(0f, 1f, t);
            transform.position = Vector3.Lerp(startPos, seatPos, eased);
            transform.rotation = Quaternion.Slerp(startRot, seat.rotation, eased);
            yield return null;
        }
        transform.position = seatPos;
        transform.rotation = seat.rotation;

        ShowOrderBubble();
        PlaySound(spawner.orderSound);
        seated = true;

        if (!spawner.tutorialShown)
        {
            spawner.tutorialShown = true;
            ShowTutorial();
        }

        // seated: start counting down waitPostOrder once per second
        InvokeRepeating(nameof(TickWaitPostOrder), 1f, 1f);
    }

    private void TickWaitPostOrder()
    {
        waitPostOrder -= 1f;
        if (waitPostOrder > 0f) return;

        // out of patience: stop counting, and get more irritated every 10 seconds
        waitPostOrder = 0f;
        CancelInvoke(nameof(TickWaitPostOrder));
        InvokeRepeating(nameof(AddIrritation), 10f, 10f);
    }

    private void AddIrritation()
    {
        Color oldColor = BubbleColor();
        irritation++;
        if (irritation >= 5) mood = Mood.Bad;
        else if (irritation >= 3) mood = Mood.Neutral;

        if (BubbleColor() == oldColor) return;
        ShowOrderBubble(); // redraw it in the new color

        if (irritation >= 6) PlaySound(spawner.angrySound);
        else if (mood == Mood.Bad) PlaySound(spawner.annoyedSound);
        else PlaySound(spawner.neutralSound);
    }

    // order tutorial first, then the serving one once it's confirmed
    private void ShowTutorial()
    {
        Vector3 side = Vector3.ProjectOnPlane(Camera.main.transform.right, Vector3.up).normalized * -0.9f;
        Alyssa.TutorialPanel.Create("Tutorial", new[] { "Read the order." }, transform, bubbleOffset + side,
            true, 0f, 0.008f, new Alyssa.TutorialPanel.PanelStyle(), confirmed =>
                Alyssa.TutorialPanel.Create("Tutorial", new[] { "Place the correct item in front of the customer." }, seat.socket.transform,
                    new Vector3(0f, 0.4f, 0f), true, 0f, 0.008f, new Alyssa.TutorialPanel.PanelStyle(), null));
    }

    private void PlaySound(AudioClip clip)
    {
        if (clip) AudioSource.PlayClipAtPoint(clip, transform.position);
    }

    // show a complaint in place of the order bubble, then bring the order back
    private void Complain(string message)
    {
        if (orderBubble) orderBubble.Dismiss(true);
        orderBubble = Alyssa.TutorialPanel.Create("Complaint", new[] { message }, transform, bubbleOffset,
            false, 0f, 0.008f, Alyssa.TutorialPanel.PanelStyle.Warning(), null);

        CancelInvoke(nameof(ShowOrderBubble));
        Invoke(nameof(ShowOrderBubble), 3f);
    }

    private void ShowOrderBubble()
    {
        if (orderBubble) orderBubble.Dismiss(true);

        Alyssa.TutorialPanel.PanelStyle style = new Alyssa.TutorialPanel.PanelStyle();
        style.accent = BubbleColor(); // border and title color

        orderBubble = Alyssa.TutorialPanel.Create("Order", new[] { order }, transform, bubbleOffset,
            false, 0f, 0.008f, style, null);
    }

    // red if very irritated, otherwise green / yellow / orange for good / neutral / bad mood
    private Color BubbleColor()
    {
        if (irritation >= 6) return new Color(0.95f, 0.2f, 0.2f);  // red
        if (mood == Mood.Good) return new Color(0.35f, 0.9f, 0.5f);    // green
        if (mood == Mood.Neutral) return new Color(1f, 0.82f, 0.2f);   // yellow
        return new Color(1f, 0.45f, 0.25f);                            // orange (Mood.Bad)
    }

    private void OnDestroy()
    {
        if (orderBubble) orderBubble.Dismiss(true);
    }

    private void TurnTowards(Vector3 direction)
    {
        if (Vector3.ProjectOnPlane(direction, Up).sqrMagnitude < 0.0001f) return;
        transform.rotation = Quaternion.RotateTowards(transform.rotation, FlatRotation(direction), turnSpeed * Time.deltaTime);
    }

    private Quaternion FlatRotation(Vector3 direction) =>
        Quaternion.LookRotation(Vector3.ProjectOnPlane(direction, Up), Up);

    private Vector3 Up => transform.parent ? transform.parent.up : Vector3.up;
}