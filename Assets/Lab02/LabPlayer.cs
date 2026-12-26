using UnityEngine;
using UnityEngine.SceneManagement;

public class LabPlayer : MonoBehaviour
{
    public Camera view;
    public Animator body;
    public SimpleFSM enemy;
    public int health = 5;
    CharacterController motor;
    float yaw = -12, pitch = 13, vertical, hurt, fire, hit;
    void Start()
    {
        motor = GetComponent<CharacterController>();
        Cursor.lockState = CursorLockMode.Locked;
    }
    public void Hit()
    {
        if (health <= 0 || enemy.health <= 0) return;
        health--;
        hurt = Time.time + .3f;
    }
    void Update()
    {
        if (Input.GetKeyDown(KeyCode.R)) SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        if (Input.GetKeyDown(KeyCode.G)) enemy.route.enabled = !enemy.route.enabled;
        if (Input.GetKeyDown(KeyCode.Escape)) Cursor.lockState = CursorLockMode.None;
        if (Input.GetMouseButtonDown(0)) Cursor.lockState = CursorLockMode.Locked;
        if (health == 0 || enemy.health == 0) { body.SetFloat("Speed",0); return; }
        if (Cursor.lockState == CursorLockMode.Locked)
        {
            yaw += Input.GetAxis("Mouse X") * 2.5f;
            pitch = Mathf.Clamp(pitch - Input.GetAxis("Mouse Y") * 2, -25, 65);
        }
        var move = Quaternion.Euler(0,yaw,0) * Vector3.ClampMagnitude(
            new Vector3(Input.GetAxisRaw("Horizontal"),0,Input.GetAxisRaw("Vertical")),1);
        float speed = Input.GetKey(KeyCode.LeftShift) ? 6 : 3.6f;
        if (move.sqrMagnitude > 0) transform.rotation = Quaternion.Slerp(transform.rotation,Quaternion.LookRotation(move),14*Time.deltaTime);
        if (motor.isGrounded) vertical = Input.GetKeyDown(KeyCode.Space) ? 6 : -2;
        vertical -= 18 * Time.deltaTime;
        motor.Move((move * speed + Vector3.up * vertical) * Time.deltaTime);
        body.SetBool("Grounded",motor.isGrounded);
        body.SetBool("Jump",vertical > 0);
        body.SetBool("FreeFall",!motor.isGrounded && vertical < -3);
        body.SetFloat("MotionSpeed",1);
        body.SetFloat("Speed",move.magnitude * speed,.1f,Time.deltaTime);
    }
    void LateUpdate()
    {
        Quaternion look = Quaternion.Euler(pitch,yaw,0);
        Vector3 pivot = transform.position + Vector3.up * 1.55f;
        Vector3 offset = look * new Vector3(.65f,0,-4);
        if (Physics.SphereCast(pivot,.2f,offset.normalized,out RaycastHit wall,offset.magnitude,SimpleFSM.Walls))
            offset = offset.normalized * Mathf.Max(.01f,wall.distance-.05f);
        view.transform.SetPositionAndRotation(pivot+offset,look);
        if (health > 0 && enemy.health > 0 && Input.GetMouseButton(0) && Time.time >= fire)
        {
            fire = Time.time + .32f;
            if (Physics.Raycast(view.transform.position,view.transform.forward,out RaycastHit h,40,SimpleFSM.Walls | (1<<10))
                && h.collider.gameObject == enemy.gameObject && !Physics.Linecast(pivot,h.point,SimpleFSM.Walls))
            {
                enemy.Hit();
                hit = Time.time + .18f;
            }
        }
    }
    void OnFootstep(AnimationEvent e) {}
    void OnLand(AnimationEvent e) {}
    void OnGUI()
    {
        GUI.color = Time.time < hurt ? Color.red : Color.white;
        GUI.Box(new Rect(16,16,320,54), $"OUTPOST   /   02       HP  {health} / 5       HOSTILE  {enemy.health} / 3\n{enemy.state}     •     {(enemy.visible ? "IN SIGHT" : "HIDDEN")}");
        GUI.color = Time.time < hit ? Color.red : Color.white;
        GUI.Label(new Rect(Screen.width/2-5,Screen.height/2-11,25,25),Time.time < hit ? "X" : "+");
        GUI.Box(new Rect(16,Screen.height-42,460,26),"WASD  Move    Shift  Run    Space  Jump    LMB  Fire    G  Path    R  Reset");
        if (health == 0 || enemy.health == 0)
            GUI.Box(new Rect(Screen.width/2-130,Screen.height/2-40,260,70),
                health == 0 ? "SIGNAL LOST\n\nR   /   Retry" : "SECTOR CLEAR\n\nR   /   Replay");
    }
}

