using System.Collections;
using System.Collections.Generic;
using UnityEngine;
//using static UnityEngine.XR.OpenXR.Features.Interactions.DPadInteraction;

public class Player : MonoBehaviour
{
    [SerializeField] float health;
    [SerializeField] Transform head;
   // [SerializeField] private SceneTransitionManager sceneTransitionManager;
    public bool dead = false;

    public void TakeDamage(float damage)
    {
        if (dead) return;
        health -= damage;


        if (health <= 0)
        {
            Debug.Log("Dead");
           // sceneTransitionManager.GoToSceneAsync(0);
            dead = true;
        }
        else
        {

            health -= damage;
        }
        // Debug.LogError(string.Format("Player health: {0}",health));
    }

    public Vector3 GetHeadPosition()
    {
        return head.position;
    }
}
