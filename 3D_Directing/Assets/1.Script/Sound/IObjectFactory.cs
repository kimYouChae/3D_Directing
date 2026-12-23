using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>풀링 대상 컴포넌트를 생성하는 팩토리</summary>
public interface IObjectFactory<T>
    where T : Component
{
    /// <summary>풀에 넣을 새 인스턴스를 생성함</summary>
    public T CreateInstance();
}
