using UnityEngine;

[DefaultExecutionOrder(100)]
public sealed class RealtorMotion : MonoBehaviour
{
    [SerializeField] Animator model;
    Rigidbody body;
    PlayerInteractor interactor;
    PlayerFear fear;
    float scaredUntil;
    float weight;
    float standing = 1;
    string current;
    static readonly int Speed = Animator.StringToHash("Speed");
    static readonly int Progress = Animator.StringToHash("Progress");

    void Awake(){body=GetComponent<Rigidbody>();}
    void OnDisable()
    {
        if (fear) fear.OnScared -= Scared;
        fear = null;
    }

    void Scared(float amount)
    {
        if (amount > 0) scaredUntil = Time.time + 1.6f;
    }

    void Update()
    {
        if (!model || Time.timeScale == 0) return;
        if (!interactor) TryGetComponent(out interactor);
        if (!fear && TryGetComponent(out fear)) fear.OnScared += Scared;
        var v = body.linearVelocity;
        float speed = new Vector2(v.x, v.z).magnitude;
        model.SetFloat(Speed, speed, .09f, Time.deltaTime);
        Component target = interactor ? interactor.HeldTarget : null;
        string action = null;
        float progress = 0;
        if (target && target is DirtSpot spot)
        {
            // A raised surface needs reaching arms instead of a floor squat.
            action = spot.Tool==0 && !spot.Raised ? "Clean" : null;
            progress = spot.ActionProgress;

        }
        else if (target && target is Ghost ghost)
        {
            action = "Exorcise";
            progress = ghost.ActionProgress;
        }
        else if (Time.time < scaredUntil || (fear && fear.Fear >= .65f * fear.maxFear))
            action = "Fear";

        if (action != null && current != action)
        {
            for (int i = 1; i <= 2; i++)
                model.CrossFadeInFixedTime(model.GetLayerName(i) + "." + action, .09f, i, 0);
            current = action;
        }
        if (action != null) model.SetFloat(Progress, progress);
        weight = Mathf.MoveTowards(weight, action == null ? 0 : 1, Time.deltaTime * 8);
        if (weight == 0) current = null;
        standing = Mathf.MoveTowards(standing, 1 - Mathf.InverseLerp(.05f, .75f, speed), Time.deltaTime * 6);
        model.SetLayerWeight(1, weight * standing);
        model.SetLayerWeight(2, weight);
    }
}
