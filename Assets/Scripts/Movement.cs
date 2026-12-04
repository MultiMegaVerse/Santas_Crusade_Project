using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Movement : MonoBehaviour
{
    [Header("Movement Speed")]
    [SerializeField] private float speed = 5f;

private Animator anim;
    // Start is called once before the first execution update
    void Start()
    {
        anim = GetComponent<Animator>();
    }

    // Update is called once per frame
    void Update()
    {
        float moveX = 0f;
        float moveY = 0f;
        if (Input.GetKey(KeyCode.W))
        {
            moveY += 1f;
            transform.position = new Vector2(transform.position.x, transform.position.y + speed);
        }
        if (Input.GetKey(KeyCode.A))
        {
            moveX -= 1f;
            transform.position = new Vector2(transform.position.x - speed, transform.position.y);
        }
        if (Input.GetKey(KeyCode.S))
        {
            moveY -= 1f;
            transform.position = new Vector2(transform.position.x, transform.position.y - speed);
        }
        if (Input.GetKey(KeyCode.D))
        {
            moveX += 1f;
            transform.position = new Vector2(transform.position.x + speed, transform.position.y);
        }

        Vector2 dir = new Vector2(moveX, moveY);
        bool isMoving = dir != Vector2.zero;

        if (anim != null)
        {
            anim.SetBool("IsMoving", isMoving);

            if (isMoving)
            {
                anim.SetFloat("MoveX", dir.x);
                anim.SetFloat("MoveY", dir.y);
            }
         }
     }
}