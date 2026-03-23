using UnityEngine;

public class TPPlayerInputController : MonoBehaviour
{
    public bool JumpPressed { get; private set; }
    public bool SprintHeld { get; private set; }
    public bool ForwardMovement { get; private set; }
    public bool BackwardMovement { get; private set; }
    public bool LeftMovement { get; private set; }
    public bool RightMovement { get; private set; }
    public float HorizontalInput { get; private set; }
    public float VerticalInput { get; private set; }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Space))
        {
            Debug.Log("Jump key pressed");
            JumpPressed = true;
        }

        SprintHeld = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
        ForwardMovement = Input.GetKey(KeyCode.W);
        BackwardMovement = Input.GetKey(KeyCode.S);
        LeftMovement = Input.GetKey(KeyCode.A);
        RightMovement = Input.GetKey(KeyCode.D);
        HorizontalInput = Input.GetAxis("Horizontal");
        VerticalInput = Input.GetAxis("Vertical");
    }

    public bool ConsumeJumpPressed()
    {
        if (!JumpPressed)
        {
            return false;
        }

        JumpPressed = false;
        return true;
    }
}
