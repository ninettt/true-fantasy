using System.Collections.Generic;
using UnityEngine;

public class PoolManager : MonoBehaviour
{
    public GameObject[] prefabs;
    List<GameObject>[] pools;

    public GameObject[] WeaponPrefabs;
    
    public Transform effectPool;
    public GameObject[] effectPrefabs;
    List<GameObject>[] effectPools;
    public GameObject[] enemyPrefabs;
    List<GameObject>[] enemyPools;

    void Awake()
    {
        pools = new List<GameObject>[prefabs.Length];
        for (int index = 0; index < pools.Length; index++)
        {
            pools[index] = new List<GameObject>();
        }

        effectPools = new List<GameObject>[effectPrefabs.Length];
        for (int index = 0; index < effectPools.Length; index++)
        {
            effectPools[index] = new List<GameObject>();
        }

        enemyPools = new List<GameObject>[enemyPrefabs.Length];
        for (int index = 0; index < enemyPools.Length; index++)
        {
            enemyPools[index] = new List<GameObject>();
        }
    }

     public GameObject Get(int index)
    {
        GameObject select = null;

        foreach (GameObject item in pools[index])
        {
            if (!item.activeSelf)
            {
                select = item;
                select.SetActive(true);
                break;
            }
        }
        if (!select)
        {
            select = Instantiate(prefabs[index], transform);
            pools[index].Add(select);
        }
        return select;
    }

    public GameObject Effect(int index)
    {
        GameObject select = null;

        foreach (GameObject item in effectPools[index])
        {
            if (!item.activeSelf)
            {
                select = item;
                select.SetActive(true);
                break;
            }
        }
        if (!select)
        {
            select = Instantiate(effectPrefabs[index], effectPool);
            effectPools[index].Add(select);
        }
        return select;
    }

    public GameObject Enemy(int index)
    {
        GameObject select = null;

        foreach (GameObject item in enemyPools[index])
        {
            if (!item.activeSelf)
            {
                select = item;
                select.SetActive(true);
                break;
            }
        }
        if (!select)
        {
            select = Instantiate(enemyPrefabs[index], transform);
            enemyPools[index].Add(select);
        }
        return select;
    }
}
