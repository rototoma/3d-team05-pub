using System;
using UnityEngine;

public class TitleController : MonoBehaviour
{
    [SerializeField] private Camera _camera;

    private void Start()
    {
        SoundManager.PlayBgm("ForestBGM");
    }
}