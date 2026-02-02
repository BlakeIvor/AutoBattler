using UnityEngine;

public class Hover : MonoBehaviour 
{
    public float offset = 5f;
    float top = 0f;
    float bottom = -5f;
    public float speed = 2f;
    public bool movingUp = true;
    void Start()
    {
        float yPos = transform.position.y;
        top = yPos + offset;
        bottom = yPos - offset;
    }

    // Update is called once per frame
    void Update()
    {
        if (movingUp)
        {
            transform.position += Vector3.up * speed * Time.deltaTime;
            if (transform.position.y >= top)
            {
                movingUp = false;
            }
        }
        else
        {
            transform.position += Vector3.down * speed * Time.deltaTime;
            if (transform.position.y <= bottom)
            {
                movingUp = true;
            }
        }
    }
}
