using System.Collections.Generic;
using UnityEngine;

namespace NonameGame
{
    public class Shooter : MonoBehaviour
    {

        [SerializeField] private Transform muzzlePoint;

        private List<ThrowableItem> throwableItemPool = new List<ThrowableItem>();


        private void Awake()
        {
            throwableItemPool.AddRange(GetComponentsInChildren<ThrowableItem>());

            foreach (var item in throwableItemPool)
            {
                item.gameObject.SetActive(false);
            }
        }


    }
}
