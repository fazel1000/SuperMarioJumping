using System;
using Assets._Scripts.FFF.Core.Managers;
using Assets._Scripts.FFF.Core.MonoBehaviours;
using Assets._Scripts.FFF.Core.ScriptableObjects;
using Assets._Scripts.FFF.Primitive.PickSystem.DataObjects;
using GameCreator.Runtime.Common;
using UnityEngine;

namespace Assets._Scripts.FFF.Primitive.PickSystem.Managers
{
    public static class Manager_Pick
    {
        public static bool Enable { get; private set; } = true;
        public static PickEventArgs PickedItem { get; private set; }
        public static GameObject ItemInHand { get; private set; }

        #region Instructions
        public static void SetEnable(bool value)
        {
            Enable = value;
        }
        public static void PickGameObject(GameObject go)
        {
            if (!Enable) return;
            var result = Manager_Core.GetGameItemFromGameObject(go);
            PickGameItem(result.gameItem, result.mono);
        }
        public static void PickGameItem(GameItemScriptableObject gameItem, Mono_Core_GameItem mono)
        {
            if (!Enable) return;
            if (gameItem != null)
            {
                var item = new PickEventArgs()
                {
                    GameItem = gameItem,
                    Mono = mono
                };
                PickedItem = item;
                RaiseOnPickItem(PickedItem);
            }
        }
        public static void ClearPickedGameItem()
        {
            if (!Enable) return;
            PickedItem = null;
            RaiseOnClearPickedGameItem();
        }

        public static void PlaceInHand(GameObject parent, GameObject prefab)
        {
            if (!Enable) return;
            if (parent == null) return;

            var result = Manager_Core.GetGameItemFromGameObject(prefab);
            if (result.gameItem == null) return;
            var gi = result.gameItem;

            var newPosition = Vector3.zero;
            var newRotation = Vector3.zero;
            var newScale = Vector3.one;
            var enableCollider = false;
            var enableKinematics = true;
            var detectCollisions = false;
            SingleLayerScriptableObject layer = null;

            if (gi.PickableItem != null)
            {
                var pi = result.gameItem.PickableItem;
                newPosition = pi.Position;
                newRotation = pi.Rotation;
                newScale = pi.Scale;
                enableCollider = pi.EnableCollider;
                enableKinematics = pi.EnableKinematics;
                detectCollisions = pi.DetectCollisions;
                layer = pi.Layer;
            }

            var newObject = GameObject.Instantiate(gi.Prefab);
            if (gi.PickableItem != null && gi.PickableItem.CreateShell)
            {
                var shell = new GameObject("Shell_" + newObject);
                shell.transform.SetParent(parent.transform);
                shell.transform.localPosition = newPosition;
                shell.transform.localRotation = Quaternion.Euler(newRotation);
                shell.transform.localScale = newScale;
                newObject.transform.SetParent(shell.transform);
                newObject.transform.localPosition = Vector3.zero;
                newObject.transform.localRotation = Quaternion.Euler(Vector3.zero);
                newObject.transform.localScale = Vector3.one;
            }
            else
            {
                newObject.transform.SetParent(parent.transform);
                newObject.transform.localPosition = newPosition;
                newObject.transform.localRotation = Quaternion.Euler(newRotation);
                newObject.transform.localScale = newScale;
            }

            var collider = newObject.GetComponent<Collider>();
            if (collider != null)
                collider.enabled = enableCollider;
            var rigidbody = newObject.GetComponent<Rigidbody>();
            if (rigidbody != null)
            {
                rigidbody.isKinematic = enableKinematics;
                rigidbody.detectCollisions = detectCollisions;
            }

            if (layer != null)
                Manager_Core.ChangeLayerRecursively(newObject, layer.Layer);

            ItemInHand = newObject;
        }

        public static void DropFromHand(GameObject dropPlaceHolder, GameObject prefab)
        {
            if (!Enable) return;
            if (dropPlaceHolder == null) return;

            var result = Manager_Core.GetGameItemFromGameObject(prefab);
            if (result.gameItem == null) return;
            var gi = result.gameItem;

            var newPosition = Vector3.zero;
            var newRotation = Vector3.zero;
            var newScale = Vector3.one;
            var enableCollider = true;
            var enableKinematics = false;
            var detectCollisions = true;
            SingleLayerScriptableObject layer = null;

            if (gi.DroppableItem != null)
            {
                var di = result.gameItem.DroppableItem;
                newPosition = di.Position;
                newRotation = di.Rotation;
                newScale = di.Scale;
                enableCollider = di.EnableCollider;
                enableKinematics = di.EnableKinematics;
                detectCollisions = di.DetectCollisions;
                layer = di.Layer;
            }

            var newObject = GameObject.Instantiate(gi.Prefab);
            newObject.transform.SetParent(dropPlaceHolder.transform);
            newObject.transform.localPosition = newPosition;
            newObject.transform.localRotation = Quaternion.Euler(newRotation);
            newObject.transform.localScale = newScale;

            var collider = newObject.GetComponent<Collider>();
            if (collider != null)
                collider.enabled = enableCollider;
            var rigidbody = newObject.GetComponent<Rigidbody>();
            if (rigidbody != null)
            {
                rigidbody.isKinematic = enableKinematics;
                rigidbody.detectCollisions = detectCollisions;

                if (gi.DroppableItem != null && gi.DroppableItem.Force > 0)
                {
                    var worldDirection = rigidbody.gameObject.transform.TransformDirection(gi.DroppableItem.ForceDirection.normalized);
                    rigidbody.AddForce(Camera.main.transform.forward * gi.DroppableItem.Force, ForceMode.Impulse);
                }
            }

            if (layer != null)
                Manager_Core.ChangeLayerRecursively(newObject, layer.Layer);

            newObject.transform.SetParent(null);

            if (gi.PickableItem != null && gi.PickableItem.CreateShell)
            {
                GameObject.Destroy(ItemInHand.transform.parent.gameObject);
            }
            else
            {
                GameObject.Destroy(ItemInHand);
            }

            ItemInHand = null;
        }

        public static void DiscardInHand()
        {
            if (!Enable) return;
            if (ItemInHand == null) return;

            var (gi, mono) = Manager_Core.GetGameItemFromGameObject(ItemInHand);
            if(gi==null)return;

            if (PickedItem!=null && PickedItem.GameItem == gi)
            {
                PickedItem = null;
            }
            if (gi.PickableItem != null && gi.PickableItem.CreateShell)
            {
                GameObject.Destroy(ItemInHand.transform.parent.gameObject);
            }
            else
            {
                GameObject.Destroy(ItemInHand);
            }

            ItemInHand = null;
        }
        #endregion

        #region Events

        #region OnPickItem
        public static event Action<PickEventArgs> OnPickItem;
        public static void RaiseOnPickItem(PickEventArgs args)
        {
            if (ApplicationManager.IsExiting) return;
            OnPickItem?.Invoke(args);
        }
        #endregion
        #region OnClearPickedGameItem
        public static event Action OnClearPickedGameItem;
        public static void RaiseOnClearPickedGameItem()
        {
            if (ApplicationManager.IsExiting) return;
            OnClearPickedGameItem?.Invoke();
        }
        #endregion 

        #endregion

        #region Props
        public static GameObject PickedGameObject()
        {
            if (PickedItem == null) return null;
            if (PickedItem.GameItem == null) return null;
            if (PickedItem.GameItem.Prefab == null) return null;
            return PickedItem.GameItem.Prefab;
        }

        public static bool HasPickedItem()
        {
            if (PickedItem == null) return false;
            if (PickedItem.GameItem == null) return false;
            if (PickedItem.GameItem.Prefab == null) return false;
            return true;
        }
        #endregion
    }
}