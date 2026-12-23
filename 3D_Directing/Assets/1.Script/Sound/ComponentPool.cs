using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Component 오브젝트를 대여, 반환하는 풀</summary>
public class ComponentPool<T> where T : Component
{
    // 반환되어 대기 중인 컴포넌트
    private readonly Queue<T> pool = new Queue<T>();

    // 이 풀이 생성한 모든 컴포넌트
    private readonly HashSet<T> allObjects = new HashSet<T>();

    // 현재 대여 중인 컴포넌트
    private readonly HashSet<T> rentedObjects = new HashSet<T>();

    // 컴포넌트를 생성할 팩토리와 풀의 부모
    private readonly IObjectFactory<T> factory;
    private readonly Transform parent;

    /// <summary>팩토리와 초기 수량으로 풀을 생성함</summary>
    public ComponentPool(
        IObjectFactory<T> factory,
        int initialCount,
        Transform parent = null)
    {
        this.factory = factory;
        this.parent = parent;

        // 호출한 쪽에서 전달한 수량만큼 미리 생성
        for (int i = 0; i < initialCount; i++)
        {
            T instance = CreateInstance();
            pool.Enqueue(instance);
        }
    }

    /// <summary>설정을 실행한 뒤 활성화해서 대여함. 바깥 값이 필요하면 Get&lt;TArg&gt;를 씀</summary>
    public T Get(Action<T> setup)
    {
        // 설정 자체를 인자로 넘김. 이 람다는 바깥 변수를 캡처하지 않아 한 번만 만들어짐
        return Get(setup, (instance, s) => s(instance));
    }

    // 예: pool.Get(entry, (source, e) => source.clip = e.Clip);
    /// <summary>설정에 필요한 값을 arg로 넘겨 대여함. 람다가 바깥 변수를 캡처하지 않아 GC 할당 없음</summary>
    public T Get<TArg>(TArg arg, Action<T, TArg> setup)
    {
        T instance;

        // 대기 중인 오브젝트가 없으면 경고 후 새로 생성
        if (pool.Count == 0)
        {
            Debug.LogWarning($"[ComponentPool] {typeof(T).Name} 풀이 고갈되어 새로 생성합니다.");
            instance = CreateInstance();
        }
        else
        {
            instance = pool.Dequeue();
        }

        rentedObjects.Add(instance);

        setup(instance, arg);
        instance.gameObject.SetActive(true);
        return instance;
    }

    /// <summary>대여 중인 컴포넌트를 비활성화하고 풀에 반환함</summary>
    public void Return(T instance)
    {
        // null 또는 이미 파괴된 컴포넌트는 반환받지 않음
        if (instance == null)
        {
            Debug.LogWarning($"[ComponentPool] {typeof(T).Name}에 null을 반환할 수 없습니다.");
            return;
        }

        // 이 풀에서 대여 중인 컴포넌트만 반환받음
        if (!rentedObjects.Remove(instance))
        {
            Debug.LogWarning($"[ComponentPool] {typeof(T).Name}이 대여 중이 아니므로 반환을 무시합니다.");
            return;
        }

        instance.gameObject.SetActive(false);
        pool.Enqueue(instance);
    }

    /// <summary>대여 중인 모든 오브젝트를 반환하고 반환한 수를 돌려줌. 씬 전환 시 호출</summary>
    public int ReturnAllRented()
    {
        List<T> objectsToReturn = new List<T>(rentedObjects);

        foreach (T instance in objectsToReturn)
        {
            Return(instance);
        }

        return objectsToReturn.Count;
    }

    /// <summary>모든 풀 오브젝트를 파괴하고 풀을 비움</summary>
    public void Clear()
    {
        // 파괴 전에 관리 목록을 비워 재진입 시 중복 처리를 막음
        List<T> objectsToDestroy = new List<T>(allObjects);
        pool.Clear();
        rentedObjects.Clear();
        allObjects.Clear();

        foreach (T instance in objectsToDestroy)
        {
            if (instance != null)
            {
                UnityEngine.Object.Destroy(instance.gameObject);
            }
        }
    }

    private T CreateInstance()
    {
        // 팩토리에서 생성하고 풀의 부모와 Transform을 초기화
        T instance = factory.CreateInstance();
        instance.gameObject.SetActive(false);
        instance.transform.SetParent(parent, false);

        allObjects.Add(instance);
        return instance;
    }
}
