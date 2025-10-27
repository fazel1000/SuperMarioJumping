using System;
using System.Collections.Generic;
using System.Linq;
using Assets._Scripts.FFF.InGame.TapAwayPuzzle.DataObjects;
using GameCreator.Runtime.Common;
using UnityEngine;
using Object = UnityEngine.Object;
using Random = UnityEngine.Random;

namespace Assets._Scripts.FFF.InGame.TapAwayPuzzle.Managers
{
    public static class Manager_TapAway
    {
        #region Const

        // forced remove counter
        private const int MAX_FORCED_REMOVES = 15;
        private static int _forcedRemoveCount = 0;
        public static int ForcedRemovesLeft => MAX_FORCED_REMOVES - _forcedRemoveCount;
        public static event Action<int> OnForcedRemoveCountChanged;

        private const int MAX_SIZE = 9;
        #endregion

        #region Fields
        private static int _realSize;
        private static int _puzzleSize = 0; // ذخیره‌ی puzzleSize برای reset
        private static float _cellDistance;
        private static GameObject _cellPrefab;
        private static Transform _parent;
        private static readonly List<TapAwayBoxData> PUZZLE_DATA = new();

        // پیاز
        private static GameObject _onionObject;
        private static bool _canPickOnion = false;
        public static bool CanPickOnion => _canPickOnion;
        public static event Action<bool> OnCanPickOnionChanged;
        #endregion

        #region Instructions

        public static void Init(int puzzleSize, GameObject parent, GameObject cellPrefab, float cellDistance, GameObject onionObject)
        {
            // ذخیره پارامترها
            _puzzleSize = puzzleSize;
            _cellDistance = cellDistance;
            _parent = parent != null ? parent.transform : null;
            _cellPrefab = cellPrefab;
            _onionObject = onionObject;

            // --- ریست شمارنده حذف اجباری ---
            _forcedRemoveCount = 0;
            OnForcedRemoveCountChanged?.Invoke(ForcedRemovesLeft);

            _canPickOnion = false;
            OnCanPickOnionChanged?.Invoke(_canPickOnion);

            // داده و مش رو بساز
            PUZZLE_DATA.Clear();
            GeneratePuzzleData(puzzleSize);
            // قبل از ساختن مش‌ها، اطمینان حاصل کن که هیچ فرزند اضافی موجود نیست
            if (_parent != null)
            {
                for (int i = _parent.childCount - 1; i >= 0; i--)
                {
                    var c = _parent.GetChild(i);
                    Object.Destroy(c.gameObject);
                }
            }
            GenerateMesh();
        }

        public static void InteractWithCell(Mono_TapAway_Cell cellComponent)
        {
            if (cellComponent == null)
            {
                Debug.LogWarning("InteractWithCell: cellComponent is null");
                return;
            }

            var (x, y, z) = cellComponent.GetVirtualIndex();
            var cellData = PUZZLE_DATA.FirstOrDefault(n => n.VirtualX == x && n.VirtualY == y && n.VirtualZ == z);

            if (cellData == null)
            {
                Debug.LogWarning($"InteractWithCell: No PUZZLE_DATA found for virtual index ({x},{y},{z})");
                return;
            }

            bool canMove = CanMove(cellData);

            if (canMove)
            {
                // حذف عادی
                RaiseOnCanMove(new TapAwayEventArg { Mono = cellComponent, IsForcedRemove = false });
                CheckCellsAndOnion();
            }
            else
            {
                if (_forcedRemoveCount < MAX_FORCED_REMOVES)
                {
                    _forcedRemoveCount++;
                    OnForcedRemoveCountChanged?.Invoke(ForcedRemovesLeft);

                    Debug.Log($"TapAway: Forced remove used on cell ({x},{y},{z}). Remaining: {ForcedRemovesLeft}");
                    // حذف اجباری — اعلام با پرچم IsForcedRemove = true
                    RaiseOnCanMove(new TapAwayEventArg { Mono = cellComponent, IsForcedRemove = true });
                    CheckCellsAndOnion();
                }
                else
                {
                    RaiseOnCanNotMove(new TapAwayEventArg { Mono = cellComponent, IsForcedRemove = false });
                }
            }
        }

        public static void SetFill(Mono_TapAway_Cell cellComponent, bool isFilled)
        {
            var (x, y, z) = cellComponent.GetVirtualIndex();
            var cell = PUZZLE_DATA.First(n => n.VirtualX == x &&
                                              n.VirtualY == y &&
                                              n.VirtualZ == z);
            cell.IsFilled = isFilled;
            CheckCellsAndOnion();
        }

        private static void CheckCellsAndOnion()
        {
            // اگر هیچ سلولی پر نباشد، اجازه برداشتن پیاز فعال شود
            if (PUZZLE_DATA.All(n => !n.IsFilled))
            {
                _canPickOnion = true;
                OnCanPickOnionChanged?.Invoke(_canPickOnion);
            }
        }
        #endregion

        #region Methods
        private static void GeneratePuzzleData(int size)
        {
            _realSize = size * 2 + 1;
            if (_realSize > MAX_SIZE)
                throw new Exception("Invalid puzzle size.");

            PopulateAllData();
            PopulateDirections();
        }

        private static void PopulateAllData()
        {
            var offset = (_realSize - 1) / 2;
            for (var x = 0; x < _realSize; x++)
            {
                for (var y = 0; y < _realSize; y++)
                {
                    for (var z = 0; z < _realSize; z++)
                    {
                        var data = new TapAwayBoxData
                        {
                            IsFilled = true,
                            VirtualX = x - offset,
                            VirtualY = y - offset,
                            VirtualZ = z - offset,
                            Direction = TapAwayDirection.None
                        };

                        // 👇 وسطی رو خالی کن
                        if (data.VirtualX == 0 && data.VirtualY == 0 && data.VirtualZ == 0)
                        {
                            data.IsFilled = false;
                        }

                        PUZZLE_DATA.Add(data);
                    }
                }
            }
        }

        private static void PopulateDirections()
        {
            for (var i = 0; i < PUZZLE_DATA.Count; i++)
            {
                var data = PUZZLE_DATA[i];
                if (data.IsCenter) continue;
                do
                {
                    data.Direction = GenerateRandomDirection();
                } while (!Validate(data));
            }
        }

        private static TapAwayDirection GenerateRandomDirection()
        {
            return (TapAwayDirection)Random.Range(1, 7);
        }

        private static bool Validate(TapAwayBoxData data)
        {
            if (!ValidateUpDown(data.VirtualX, data.VirtualZ)) return false;
            if (!ValidateLeftRight(data.VirtualY, data.VirtualZ)) return false;
            return ValidateForwardBackward(data.VirtualX, data.VirtualY);
        }

        private static bool ValidateUpDown(int x, int z)
        {
            var cells = PUZZLE_DATA.Where(n => n.VirtualZ == z && n.VirtualX == x).ToList();
            var UpCells = cells.Where(n => n.Direction == TapAwayDirection.Up).ToList();
            var DownCells = cells.Where(n => n.Direction == TapAwayDirection.Down).ToList();

            if (!UpCells.Any() || !DownCells.Any()) return true;

            return DownCells.Max(n => n.VirtualY) < UpCells.Min(n => n.VirtualY);
        }

        private static bool ValidateLeftRight(int y, int z)
        {
            var cells = PUZZLE_DATA.Where(n => n.VirtualZ == z && n.VirtualY == y).ToList();
            var leftCells = cells.Where(n => n.Direction == TapAwayDirection.Left).ToList();
            var rightCells = cells.Where(n => n.Direction == TapAwayDirection.Right).ToList();

            if (!leftCells.Any() || !rightCells.Any()) return true;

            return rightCells.Max(n => n.VirtualX) < leftCells.Min(n => n.VirtualX);
        }

        private static bool ValidateForwardBackward(int x, int y)
        {
            var cells = PUZZLE_DATA.Where(n => n.VirtualX == x && n.VirtualY == y).ToList();
            return !(cells.Any(n => n.Direction == TapAwayDirection.Forward) &&
                     cells.Any(n => n.Direction == TapAwayDirection.Backward));
        }

        private static void GenerateMesh()
        {
            var offset = (_realSize - 1) / 2;
            for (var x = -offset; x <= offset; x++)
            {
                for (var y = -offset; y <= offset; y++)
                {
                    for (var z = -offset; z <= offset; z++)
                    {
                        var cell = PUZZLE_DATA.First(n => n.VirtualX == x && n.VirtualY == y && n.VirtualZ == z);

                        if (!cell.IsFilled)
                            continue; // 👈 سلول وسطی اسپاون نشه

                        var spawnPosition = new Vector3(
                            cell.VirtualX * _cellDistance + _parent.position.x,
                            cell.VirtualY * _cellDistance + _parent.position.y,
                            cell.VirtualZ * _cellDistance + _parent.position.z);

                        var spawnRotation = GetDirectionAsQuaternion(cell.Direction);
                        var mesh = SpawnObject(spawnPosition, spawnRotation);
                        mesh.name = $"Cell ({x},{y},{z})";

                        var mono = mesh.GetComponent<Mono_TapAway_Cell>();
                        mono.SetVirtualIndex(x, y, z);
                        // در صورت نیاز میتوان جهت را نیز به mono اختصاص داد:
                        mono.Direction = cell.Direction;
                    }
                }
            }
        }

        /// <summary>
        /// Completely reset the puzzle: destroy existing spawned cells (children of _parent),
        /// reset forced remove counter and onion flag, regenerate PUZZLE_DATA and respawn all cells.
        /// This ensures both previously deleted and existing cells are re-instantiated (fresh).
        /// </summary>
        public static void ResetPuzzle()
        {
            if (_parent == null || _cellPrefab == null)
            {
                Debug.LogWarning("[Manager_TapAway] Cannot ResetPuzzle: Manager not initialized. Call Init first or provide parameters.");
                return;
            }

            // Destroy existing children under parent
            for (int i = _parent.childCount - 1; i >= 0; i--)
            {
                var child = _parent.GetChild(i).gameObject;
                Object.Destroy(child);
            }

            // Reset counters and states
            _forcedRemoveCount = 0;
            OnForcedRemoveCountChanged?.Invoke(ForcedRemovesLeft);

            _canPickOnion = false;
            OnCanPickOnionChanged?.Invoke(_canPickOnion);

            // Recreate data + mesh using stored puzzle size
            PUZZLE_DATA.Clear();
            GeneratePuzzleData(_puzzleSize);
            GenerateMesh();

            Debug.Log("[Manager_TapAway] Puzzle ResetPuzzle called: all cells respawned and forced removes reset.");
        }

        private static Quaternion GetDirectionAsQuaternion(TapAwayDirection cellDirection)
        {
            return cellDirection switch
            {
                TapAwayDirection.Down => Quaternion.Euler(180f, 0f, 0f),
                TapAwayDirection.Left => Quaternion.Euler(0f, 0f, -90f),
                TapAwayDirection.Right => Quaternion.Euler(0f, 0f, 90f),
                TapAwayDirection.Forward => Quaternion.Euler(90f, 0f, 0f),
                TapAwayDirection.Backward => Quaternion.Euler(-90f, 0f, 0f),
                _ => Quaternion.Euler(0f, 0f, 0f)
            };
        }

        private static GameObject SpawnObject(Vector3 position, Quaternion rotation)
        {
            var newObject = Object.Instantiate(_cellPrefab);
            newObject.transform.SetParent(_parent, false);
            newObject.transform.position = position;
            newObject.transform.rotation = rotation;
            return newObject;
        }

        private static bool CanMove(TapAwayBoxData cell)
        {
            if (cell.Direction == TapAwayDirection.None) return false;

            switch (cell.Direction)
            {
                case TapAwayDirection.Up:
                    return !PUZZLE_DATA
                        .Where(n => n.VirtualX == cell.VirtualX && n.VirtualZ == cell.VirtualZ && n.VirtualY > cell.VirtualY)
                        .Any(n => n.IsFilled);

                case TapAwayDirection.Down:
                    return !PUZZLE_DATA
                        .Where(n => n.VirtualX == cell.VirtualX && n.VirtualZ == cell.VirtualZ && n.VirtualY < cell.VirtualY)
                        .Any(n => n.IsFilled);

                case TapAwayDirection.Right:
                    return !PUZZLE_DATA
                        .Where(n => n.VirtualY == cell.VirtualY && n.VirtualZ == cell.VirtualZ && n.VirtualX < cell.VirtualX)
                        .Any(n => n.IsFilled);

                case TapAwayDirection.Left:
                    return !PUZZLE_DATA
                        .Where(n => n.VirtualY == cell.VirtualY && n.VirtualZ == cell.VirtualZ && n.VirtualX > cell.VirtualX)
                        .Any(n => n.IsFilled);

                case TapAwayDirection.Forward:
                    return !PUZZLE_DATA
                        .Where(n => n.VirtualX == cell.VirtualX && n.VirtualY == cell.VirtualY && n.VirtualZ > cell.VirtualZ)
                        .Any(n => n.IsFilled);

                case TapAwayDirection.Backward:
                    return !PUZZLE_DATA
                        .Where(n => n.VirtualX == cell.VirtualX && n.VirtualY == cell.VirtualY && n.VirtualZ < cell.VirtualZ)
                        .Any(n => n.IsFilled);

                default:
                    throw new ArgumentOutOfRangeException();
            }
        }
        #endregion

        #region Events
        public static event Action<TapAwayEventArg> OnCanMove;
        public static void RaiseOnCanMove(TapAwayEventArg arg)
        {
            if (ApplicationManager.IsExiting) return;
            OnCanMove?.Invoke(arg);
        }

        public static event Action<TapAwayEventArg> OnCanNotMove;
        public static void RaiseOnCanNotMove(TapAwayEventArg arg)
        {
            if (ApplicationManager.IsExiting) return;
            OnCanNotMove?.Invoke(arg);
        }
        #endregion
    }
}