using System;
using System.Collections.Generic;
using System.Linq;
using Assets._Scripts.FFF.Core.DataObjects;
using Assets._Scripts.FFF.Core.Managers;
using Assets._Scripts.FFF.Core.ScriptableObjects;
using GameCreator.Runtime.Common;
using UnityEngine;

namespace Assets._Scripts.FFF.Core.MonoBehaviours
{
    [AddComponentMenu("FFF/Core/Game Item")]
    //[RequireComponent(typeof(Collider))]
    [DisallowMultipleComponent]
    public class Mono_Core_GameItem : MonoBehaviour
    {
        #region Private Fields
        private bool _enabled = true;
        private bool _isDestroyed = false;
        private Collider _collider;

        public static event Action<TriggerData> OnTriggerDataEnter;
        public static event Action<TriggerData> OnTriggerDataExit;
        #endregion

        #region SerializeField
        [SerializeField] private GameItemScriptableObject _gameItem;

        [Header("Interact System")]
        [SerializeField] private string _defaultInteractText = "[Nothing]";
        [SerializeField] private List<GameItemStateScriptableObject> _currentStates = new();

        [Header("Use System")]
        [SerializeField] private bool _enableAsUseSource;
        [SerializeField] private bool _enableAsUseTarget;
        #endregion

        #region NonSerialized

        [NonSerialized] public Args Args;
        public event Action<GameObject> OnKill;

        #endregion

        #region Mono

        private void Awake()
        {
            Args = new Args(this);
        }
        private void Start()
        {
            _collider = GetComponent<Collider>();
            if (_collider == null)
            {
                Debug.LogWarning($"GameItem: No collider for: {this.gameObject.name}");
            }
        }

        private void OnEnable()
        {
            _enabled = true;
        }

        private void OnDisable()
        {
            _enabled = false;
        }

        private void OnDestroy()
        {
            _isDestroyed = true;
            OnKill?.Invoke(gameObject);
        }

        private void OnTriggerEnter(Collider other)
        {
            if (ApplicationManager.IsExiting) return;
            if (_collider == null) return;
            if (_isDestroyed) return;

            var (otherGameItem, otherMono) = Manager_Core.GetGameItemFromGameObject(other.gameObject);
            if (otherMono == null || otherGameItem == null) return;

            OnTriggerDataEnter?.Invoke(new TriggerData
            {
                ZoneCollider = _collider,
                ZoneGameItem = _gameItem,
                ZoneMono = this,

                OtherCollider = other,
                OtherGameItem = otherGameItem,
                OtherMono = otherMono
            });
        }

        private void OnTriggerExit(Collider other)
        {
            if (ApplicationManager.IsExiting) return;
            if (_collider == null) return;

            var (otherGameItem, otherMono) = Manager_Core.GetGameItemFromGameObject(other.gameObject);
            if (otherMono == null || otherGameItem == null) return;

            OnTriggerDataExit?.Invoke(new TriggerData
            {
                ZoneCollider = _collider,
                ZoneGameItem = _gameItem,
                ZoneMono = this,

                OtherCollider = other,
                OtherGameItem = otherGameItem,
                OtherMono = otherMono
            });
        }
        #endregion

        #region Methods
        public GameItemScriptableObject GetGameItem()
        {
            return _gameItem;
        }

        public string GetInteractText(GameObject source)
        {
            if (!_enabled) return string.Empty;

            if (_gameItem == null)
                return _defaultInteractText;

            if (_gameItem.InteractTextRule == null)
                return _defaultInteractText;

            if (_gameItem.InteractTextRule.Rules == null || _gameItem.InteractTextRule.Rules.Count == 0)
                return _gameItem.InteractTextRule.DefaultInteractText;

            var roles = _gameItem.InteractTextRule.Rules.OrderBy(n => n.Priority).ToList();

            for (var i = 0; i < roles.Count; i++)
            {
                var role = _gameItem.InteractTextRule.Rules[i];
                if (IsMatchRole(source, role))
                {
                    return role.Text;
                }
            }

            return _gameItem.InteractTextRule.DefaultInteractText;
        }

        private bool IsMatchRole(GameObject source, InteractTextGameItemRuleData role)
        {
            var (sourceGameItem, sourceMono) = Manager_Core.GetGameItemFromGameObject(source);

            var matchSource = role.AnySource || sourceGameItem == role.Source;
            var matchType = role.AnyType || _gameItem.Types.Contains(role.Type);
            var matchState = role.AnyState ||
                             (role.Exact ?
                                 Manager_Core.ContainsExactStates(_currentStates, role.ContainsStates)
                                 : Manager_Core.ContainsStates(_currentStates, role.ContainsStates));

            return matchState && matchSource && matchType;
        }



        public void GameItemStateAdd(GameItemStateScriptableObject state)
        {
            if (state == null) return;
            if (_currentStates.Contains(state)) return;
            _currentStates.Add(state);
            var arg = new GameItemStateEventArgs
            {
                GameItem = _gameItem,
                Mono = this,
                States = _currentStates,
                AffectedState = state
            };
            Manager_Core.RaiseOnGameItemStateChanged(arg);
        }
        public void GameItemStateRemove(GameItemStateScriptableObject state)
        {
            if (state == null) return;
            if (!_currentStates.Contains(state)) return;
            _currentStates.Remove(state);
            var arg = new GameItemStateEventArgs
            {
                GameItem = _gameItem,
                Mono = this,
                States = _currentStates,
                AffectedState = state
            };
            Manager_Core.RaiseOnGameItemStateChanged(arg);
        }
        public void GameItemStateClear()
        {
            if (!_currentStates.Any()) return;
            foreach (var gis in _currentStates)
            {
                GameItemStateRemove(gis);
            }
        }
        public void GameItemStateReplace(GameItemStateScriptableObject fromState, GameItemStateScriptableObject toState)
        {
            if (fromState == null) return;
            if (toState == null) return;
            if (!_currentStates.Contains(fromState)) return;
            GameItemStateRemove(fromState);
            GameItemStateAdd(toState);
        }
        public void GameItemStateToggle(GameItemStateScriptableObject state)
        {
            if (state == null) return;
            if (_currentStates.Contains(state))
            {
                GameItemStateRemove(state);
            }
            else
            {
                GameItemStateAdd(state);
            }
        }
        public List<GameItemStateScriptableObject> GetGameItemStates()
        {
            return _currentStates;
        }
        #endregion
    }
}