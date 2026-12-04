using UnityEngine;

[System.Serializable]
public class Gaussian
{
    public float mean;
    public float stdDev;

    public Gaussian(float mean, float stdDev)
    {
        this.mean = mean;
        this.stdDev = stdDev;
    }
    public float Sample() // doing random Gaussian sampling with uniform random sampling and transforming
    {
        float u1 = 1f - Random.value;
        float u2 = Random.value;
        return mean + stdDev * Mathf.Sqrt(-2f * Mathf.Log(u1)) * Mathf.Sin(2f * Mathf.PI * u2);
    }
}

[System.Serializable]
public class CustomerType
{
    public Customer model;
    public Gaussian waitOutside = new Gaussian(45f, 10f);
    public Gaussian waitPostOrder = new Gaussian(45f, 10f);
    public Gaussian startingTip = new Gaussian(6f, 2f);

    // chance of each starting mood (should add up to 1)
    public float goodChance = 0.7f;
    public float neutralChance = 0.2f;
    public float badChance = 0.1f;

    public float[] orderProbabilities; // left empty for now

    public AudioClip spawnSound;
    public AudioClip leaveLineSound;
}
