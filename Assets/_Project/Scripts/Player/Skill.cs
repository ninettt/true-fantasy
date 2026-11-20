using UnityEngine;

public class Skill : MonoBehaviour
{
    Player player;
    [Header("电球")]
    public Transform LightballPos;
    public float Lightballspeed;
    public float Lightballcount;
    void Start()
    {
        player = GetComponent<Player>();
        InitLightball();
    }

    void Update()
    {
        LightballPos.Rotate(Vector3.back * Lightballspeed * Time.deltaTime);
    }

    void FixedUpdate()
    {
        
    }

    public void InitLightball()
    {
        for (int index = 0; index < Lightballcount; index++)
        {
            Transform bullet;

            if (index < LightballPos.childCount)
            {
                bullet = LightballPos.GetChild(index);   
            }
            else
            {
                bullet = Instantiate(GameManager.instance.pool.WeaponPrefabs[0], LightballPos).transform;
            }
            bullet.localPosition = Vector3.zero;
            bullet.localRotation = Quaternion.identity;
            Vector3 rotVec = Vector3.forward * 360 * index / Lightballcount;
            bullet.Rotate(rotVec);
            bullet.Translate(bullet.up * 1.5f, Space.World);
            //bullet.GetComponent<Bullet>().Init(damage, -100, Vector3.zero);
        }
    }
}
