using UnityEngine;
using Pathfinding;

public class SimpleFSM : MonoBehaviour
{
    public enum State { Patrol, Chase, Attack, Dead }
    public State state;
    public LabPlayer player;
    public Transform[] patrol;
    public Animator alien;
    public Bullet shot;
    public float sight = 15, range = 8, walk = 2, run = 4;
    public int health = 3;
    public const int Walls = 1 << 8;
    int index;
    float memory, nextShot, nextPath, flash;
    Vector3 lastSeen, goal;
    Seeker seeker;
    public LineRenderer route;
    public bool visible;
    readonly System.Collections.Generic.List<Vector3> path = new System.Collections.Generic.List<Vector3>();
    int node;
    public Vector3 Eye => transform.position + Vector3.up * .85f;

    void Start()
    {
        seeker = GetComponent<Seeker>();
        alien.Play("Walk");
    }

    public void Hit()
    {
        if (state == State.Dead) return;
        if (--health <= 0)
        {
            state = State.Dead;
            alien.CrossFadeInFixedTime("Dead", .08f);
            GetComponent<Collider>().enabled = false;
            route.positionCount = 0;
            return;
        }
        lastSeen = player.transform.position;
        memory = Time.time + 3;
        flash = Time.time + .28f;
        alien.Play("Hit", 0, 0);
    }

    void Update()
    {
        if (state == State.Dead || player.health <= 0) return;
        Vector3 delta = player.transform.position - transform.position;
        float distance = delta.magnitude;
        Vector3 target = player.transform.position + Vector3.up;
        visible = distance < sight && (distance < 3 || Vector3.Dot(transform.forward, delta.normalized) > .34f)
            && !Physics.Linecast(Eye, target, Walls);
        if (visible)
        {
            memory = Time.time + 2.5f;
            lastSeen = player.transform.position;
        }
        State desired = visible && distance <= range ? State.Attack :
            Time.time < memory ? State.Chase : State.Patrol;
        if (desired != state)
        {
            state = desired;
            nextPath = 0;
            path.Clear();
            route.positionCount = 0;
            if (state == State.Attack) nextShot = Time.time + .35f;
        }
        if (Time.time < flash) return;
        string clip = state == State.Attack ? "Attack" : "Walk";
        if (!alien.IsInTransition(0) && !alien.GetCurrentAnimatorStateInfo(0).IsName(clip))
            alien.CrossFadeInFixedTime(clip, .12f);
        alien.speed = state == State.Chase ? 1.55f : 1;
        if (state == State.Attack)
        {
            Face(delta);
            if (Time.time >= nextShot)
            {
                nextShot = Time.time + 1.25f;
                var b = Instantiate(shot, Eye, Quaternion.LookRotation(target - Eye));
                b.gameObject.SetActive(true);
            }
            return;
        }
        goal = state == State.Chase ? lastSeen : patrol[index].position;
        goal.y = 0;
        if ((goal - transform.position).sqrMagnitude < .36f)
        {
            if (state == State.Patrol) index = (index + 1) % patrol.Length;
            else if (!visible) memory = 0;
            nextPath = 0;
            return;
        }
        if (Time.time >= nextPath && seeker.IsDone())
        {
            nextPath = Time.time + (state == State.Chase ? .3f : 1);
            seeker.StartPath(transform.position, goal, Receive);
        }
        while (node < path.Count && (path[node] - transform.position).sqrMagnitude < .025f) node++;
        if (node >= path.Count) return;
        Face(path[node] - transform.position);
        transform.position = Vector3.MoveTowards(transform.position, path[node],
            (state == State.Chase ? run : walk) * Time.deltaTime);
    }

    void Receive(Pathfinding.Path result)
    {
        if (result.error || state == State.Dead || state == State.Attack) return;
        path.Clear();
        node = 0;
        route.positionCount = result.vectorPath.Count;
        foreach (var p in result.vectorPath)
        {
            Vector3 flat = new Vector3(p.x, 0, p.z);
            route.SetPosition(path.Count, flat + Vector3.up * .06f);
            path.Add(flat);
        }
    }

    void Face(Vector3 direction)
    {
        direction.y = 0;
        if (direction.sqrMagnitude > .0001f)
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(direction), 400 * Time.deltaTime);
    }
}
