using System;
using System.Collections;
using GameCreator.Runtime.Common;
using UnityEngine;

public class Mono_Test : MonoBehaviour
{

    public static event Action OnEverySecond;


    private Coroutine _coForEver;

    private void Start()
    {
        _coForEver = StartCoroutine(TriggerEventEveryFewSeconds());
    }

    private void OnDisable()
    {
        StopCoroutine(_coForEver);
    }

    private IEnumerator TriggerEventEveryFewSeconds()
    {
        do
        {
            yield return new WaitForSeconds(1);
            OnEverySecond?.Invoke();
        } while (!ApplicationManager.IsExiting);
    }
}
