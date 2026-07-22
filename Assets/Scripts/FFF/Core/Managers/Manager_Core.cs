using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Assets._Scripts.FFF.Core.DataObjects;
using Assets._Scripts.FFF.Core.MonoBehaviours;
using Assets._Scripts.FFF.Core.ScriptableObjects;
using GameCreator.Runtime.Common;
using UnityEngine;

namespace Assets._Scripts.FFF.Core.Managers
{
    public static class Manager_Core
    {
        #region Methods
        #region GameItem
        public static string GetGameItemName(GameObject go)
        {
            if (go == null) return string.Empty;

            var mono = go.GetComponent<Mono_Core_GameItem>();
            if (mono == null) return string.Empty;

            var gameItem = mono.GetGameItem();
            if (gameItem == null) return string.Empty;

            return gameItem.Name;
        }
        public static double GetGameItemWeight(GameObject go)
        {
            if (go == null) return 0;

            var mono = go.GetComponent<Mono_Core_GameItem>();
            if (mono == null) return 0;

            var gameItem = mono.GetGameItem();
            if (gameItem == null) return 0;

            return gameItem.Weight;
        }
        public static double GetGameItemPrice(GameObject go)
        {
            if (go == null) return 0;

            var mono = go.GetComponent<Mono_Core_GameItem>();
            if (mono == null) return 0;

            var gameItem = mono.GetGameItem();
            if (gameItem == null) return 0;

            return gameItem.Price;
        }
        public static double GetGameItemMaxStack(GameObject go)
        {
            if (go == null) return 0;

            var mono = go.GetComponent<Mono_Core_GameItem>();
            if (mono == null) return 0;

            var gameItem = mono.GetGameItem();
            if (gameItem == null) return 0;

            return gameItem.MaxStack;
        }
        public static Sprite GetGameItemSprite(GameObject go)
        {
            if (go == null) return null;

            var mono = go.GetComponent<Mono_Core_GameItem>();
            if (mono == null) return null;

            var gameItem = mono.GetGameItem();
            if (gameItem == null) return null;

            return gameItem.Sprite;
        }
        public static GameObject GetGameItemPrefab(GameItemScriptableObject gi)
        {
            if (gi == null) return null;
            return gi.Prefab;
        }
        public static bool IsGameItem(GameObject go, GameItemScriptableObject gameItem)
        {
            if (go == null) return false;
            if (gameItem == null) return false;

            var mono = go.GetComponent<Mono_Core_GameItem>();
            if (mono == null) return false;

            var gi = mono.GetGameItem();
            if (gi == null) return false;

            return gameItem == gi;
        }
        public static bool IsGameItemType(GameObject go, GameItemTypeScriptableObject gameItemType)
        {
            if (go == null) return false;

            var mono = go.GetComponent<Mono_Core_GameItem>();
            if (mono == null) return false;

            var gi = mono.GetGameItem();
            if (gi == null) return false;

            return gi.Types != null && gi.Types.Contains(gameItemType);
        }
        public static (GameItemScriptableObject gameItem, Mono_Core_GameItem mono) GetGameItemFromGameObject(
            GameObject go)
        {
            if (go == null) return (null, null);
            var mono = go.GetComponent<Mono_Core_GameItem>();
            if (mono == null) return (null, null);
            var gameItem = mono.GetGameItem();
            return (gameItem, mono);
        }
        #endregion

        #region State
        public static void GameItemStateAdd(GameObject go, GameItemStateScriptableObject state)
        {
            var (gameItem, mono) = GetGameItemFromGameObject(go);
            if (mono != null)
            {
                mono.GameItemStateAdd(state);
            }
        }
        public static void GameItemStateRemove(GameObject go, GameItemStateScriptableObject state)
        {
            var (gameItem, mono) = GetGameItemFromGameObject(go);
            if (mono != null)
            {
                mono.GameItemStateRemove(state);
            }
        }
        public static void GameItemStateClear(GameObject go)
        {
            var (gameItem, mono) = GetGameItemFromGameObject(go);
            if (mono != null)
            {
                mono.GameItemStateClear();
            }
        }
        public static void GameItemStateReplace(GameObject go, GameItemStateScriptableObject fromState, GameItemStateScriptableObject toState)
        {
            var (gameItem, mono) = GetGameItemFromGameObject(go);
            if (mono != null)
            {
                mono.GameItemStateReplace(fromState, toState);
            }
        }
        public static void GameItemStateToggle(GameObject go, GameItemStateScriptableObject state)
        {
            var (gameItem, mono) = GetGameItemFromGameObject(go);
            if (mono != null)
            {
                mono.GameItemStateToggle(state);
            }
        }
        public static bool ContainsStates(List<GameItemStateScriptableObject> src, List<GameItemStateScriptableObject> states)
        {
            foreach (var state in states)
            {
                if (!src.Contains(state))
                    return false;
            }
            return true;
        }
        public static bool ContainsExactStates(List<GameItemStateScriptableObject> src, List<GameItemStateScriptableObject> states)
        {
            return src.Count == states.Count && ContainsStates(src, states);
        }
        public static string GetStateNames(List<GameItemStateScriptableObject> states)
        {
            return states.Count switch
            {
                0 => "",
                1 => states[0].Title,
                _ => states.Select(n => n.Title).Aggregate((a, b) => a + ", " + b)
            };
        }
        #endregion

        #region Etc
        public static string ConvertToString(double value, string format)
        {
            return string.IsNullOrEmpty(format)
                ? Convert.ToString(value, CultureInfo.InvariantCulture)
                : value.ToString(format);
        }
        public static void ChangeLayerRecursively(GameObject obj, int newLayer)
        {
            if (obj == null)
                return;

            obj.layer = newLayer;

            foreach (Transform child in obj.transform)
            {
                if (child == null)
                    continue;

                ChangeLayerRecursively(child.gameObject, newLayer);
            }
        }
        #endregion
        #endregion

        #region OnGameItemStateChanged
        public static event Action<GameItemStateEventArgs> OnGameItemStateChanged;
        public static void RaiseOnGameItemStateChanged(GameItemStateEventArgs args)
        {
            if (ApplicationManager.IsExiting) return;
            OnGameItemStateChanged?.Invoke(args);
        }
        #endregion

       
    }
}