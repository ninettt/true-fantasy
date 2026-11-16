using System;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.InputSystem;

public class Eye : MonoBehaviour
{
    [SerializeField] Camera cam;
    private Vector2 mousePos;
    public Vector3 world;
    public Vector2 eyeDir;
    private float angle;

    void OnMouse(InputValue mouse) => mousePos = mouse.Get<Vector2>();

    void Start()
    {
        
    }

    private void Update()
    {
        world = cam.ScreenToWorldPoint(mousePos);
        world.z = 0;
        eyeDir = ((Vector2)world - (Vector2)transform.position).normalized;
        angle = Mathf.Atan2(eyeDir.x, eyeDir.y) * Mathf.Rad2Deg;
        transform.rotation = Quaternion.Euler(0, 0, -(angle - 90));
    }

    public void FixedUpdate()
    {

    }

    
}
