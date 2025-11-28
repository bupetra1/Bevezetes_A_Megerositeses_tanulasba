using Unity.MLAgents;
using Unity.MLAgents.Actuators;
using Unity.MLAgents.Sensors;
using UnityEngine;

public class BallAgent3 : Agent
{
    public float moveForce = 2f;
    public float forwardForce = 40f;    // lejtőn előre gurulás ereje

    private Rigidbody rb;
    private Vector3 startPos;
    private bool isOnMap = true;

    private Renderer rend;
    private Color originalColor;

    void Start()
    {
        rb = GetComponent<Rigidbody>();
        startPos = transform.position;

        rend = GetComponent<Renderer>();
        if (rend != null)
            originalColor = rend.material.color;
    }

    public override void OnEpisodeBegin()
    {
        transform.position = startPos;
        rb.velocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;

        isOnMap = true;

        if (rend != null)
            rend.material.color = originalColor;
    }

    // ==== MEGFIGYELÉSEK ====
    public override void CollectObservations(VectorSensor sensor)
    {
        // oldalirányú pozíció (x)
        sensor.AddObservation(transform.position.x);

        // sebesség x és z irányban
        sensor.AddObservation(rb.velocity.x);
        sensor.AddObservation(rb.velocity.z);

        // pályán van-e (Map)
        sensor.AddObservation(isOnMap ? 1f : 0f);
    }

    // ==== AKCIÓK + JUTALOM ====
    public override void OnActionReceived(ActionBuffers actions)
    {
        float moveX = actions.ContinuousActions[0];

        // bal–jobb mozgatás
        Vector3 sideways = new Vector3(moveX * moveForce, 0f, 0f);
        rb.AddForce(sideways, ForceMode.Force);

        // folyamatos előre gurulás a lejtőn
        Vector3 forward = transform.forward * forwardForce;
        rb.AddForce(forward, ForceMode.Force);

        // kis jutalom, ha pályán marad
        if (isOnMap)
        {
            AddReward(0.1f * Time.fixedDeltaTime);
            if (rend != null)
                rend.material.color = Color.green;
        }
    }

    // ==== ÜTKÖZÉSEK ====
    public void OnCollisionEnter(Collision collision)
    {
        if (collision.gameObject.CompareTag("Map"))
        {
            isOnMap = true;
            AddReward(0.1f);
        }

        if (collision.gameObject.CompareTag("Obstacle"))
        {
            AddReward(-1f);
            if (rend != null)
                rend.material.color = Color.red;
            EndEpisode();
        }
    }

    void OnCollisionExit(Collision collision)
    {
        if (collision.gameObject.CompareTag("Map"))
        {
            isOnMap = false;
            if (rend != null)
                rend.material.color = Color.yellow;
        }
    }

    void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("DeathZones"))
        {
            AddReward(-1f);
            if (rend != null)
                rend.material.color = Color.red;
            EndEpisode();
        }

        if (other.CompareTag("Goal"))
        {
            AddReward(+8f);
            if (rend != null)
                rend.material.color = Color.blue;
            EndEpisode();
        }

        // 🔵 EMELKEDŐ BÓNUSZ – csak plusz pont, semmi más
        if (other.CompareTag("Ramp"))
        {
            AddReward(+4f);   // állítsd ízlés szerint 1–3 közé
        }
    }

    // opcionális – kézzel tesztelni, hogy tud-e balra/jobbra menni
    public override void Heuristic(in ActionBuffers actionsOut)
    {
        var c = actionsOut.ContinuousActions;
        float h = 0f;
        if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) h = -1f;
        else if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) h = 1f;
        c[0] = h;
    }
}
