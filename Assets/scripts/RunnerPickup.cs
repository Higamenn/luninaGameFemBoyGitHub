using UnityEngine;
public class RunnerPickup : MonoBehaviour
{
    bool collected;
    void Update()
    {
        if (GameManager.Instance.IsRunning) transform.Rotate(0, 100 * Time.deltaTime, 65 * Time.deltaTime);
    }
    public void Collect()
    {
        if (collected || !GameManager.Instance.IsRunning) return;
        collected = true;
        GameManager.Instance.AddPickup();
        gameObject.SetActive(false); Destroy(gameObject);
    }
}
