
using UnityEngine;
using UnityEngine.AI;
using System.Collections;

public class MovementSlowEffect : MonoBehaviour
{
    private NavMeshAgent agent;
    private Coroutine slowCoroutine;
    private float normalSpeed;

    void Awake()
    {
        agent = GetComponent<NavMeshAgent>();

        if (agent != null)
            normalSpeed = agent.speed;
    }

    public void ApplySlow(float slowPercent, float duration)
    {
        if (agent == null)
            return;

        if (slowCoroutine != null)
            StopCoroutine(slowCoroutine);

        slowCoroutine = StartCoroutine(
            SlowRoutine(slowPercent, duration)
        );
    }

    private IEnumerator SlowRoutine(float slowPercent, float duration)
    {
        agent.speed = normalSpeed * (1f - slowPercent);

        yield return new WaitForSeconds(duration);

        agent.speed = normalSpeed;
        slowCoroutine = null;
    }
}
