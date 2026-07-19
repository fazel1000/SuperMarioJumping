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
        #region Constants

        private const int MAX_FORCED_REMOVES = 15;
        private const int MAX_SIZE = 9;

        #endregion

        #region Timer Events

        private static bool _firstCellRemovalReported;

        /// <summary>
        /// هنگام اولین حذف معتبر سلول اجرا می‌شود.
        /// </summary>
        public static event Action OnFirstCellRemoved;

        /// <summary>
        /// هنگام ساخت یا ریست دوباره پازل اجرا می‌شود.
        /// </summary>
        public static event Action OnPuzzleReset;

        #endregion

        #region Forced Remove Counter

        private static int _forcedRemoveCount;

        public static int ForcedRemovesLeft =>
            MAX_FORCED_REMOVES - _forcedRemoveCount;

        public static event Action<int>
            OnForcedRemoveCountChanged;

        #endregion

        #region Puzzle Fields

        private static int _puzzleSize;
        private static int _realSize;

        private static float _cellDistance;

        private static GameObject _cellPrefab;
        private static GameObject _onionObject;

        private static Transform _parent;

        private static readonly List<TapAwayBoxData>
            PUZZLE_DATA = new();

        public static bool IsInitialized =>
            _parent != null &&
            _cellPrefab != null &&
            _puzzleSize >= 0;

        #endregion

        #region Onion

        private static bool _canPickOnion;

        public static bool CanPickOnion =>
            _canPickOnion;

        public static event Action<bool>
            OnCanPickOnionChanged;

        #endregion

        #region Public Methods

        public static void Init(
            int puzzleSize,
            GameObject parent,
            GameObject cellPrefab,
            float cellDistance,
            GameObject onionObject)
        {
            if (parent == null)
            {
                Debug.LogError(
                    "Manager_TapAway: Parent is not assigned."
                );

                return;
            }

            if (cellPrefab == null)
            {
                Debug.LogError(
                    "Manager_TapAway: Cell Prefab is not assigned."
                );

                return;
            }

            _puzzleSize = puzzleSize;
            _cellDistance = cellDistance;
            _parent = parent.transform;
            _cellPrefab = cellPrefab;
            _onionObject = onionObject;

            RebuildPuzzle();
        }

        public static void ResetPuzzle()
        {
            if (!IsInitialized)
            {
                Debug.LogWarning(
                    "Manager_TapAway: Puzzle has not been initialized yet."
                );

                return;
            }

            RebuildPuzzle();

            Debug.Log(
                "TapAway puzzle was reset and rebuilt."
            );
        }

        public static void InteractWithCell(
            Mono_TapAway_Cell cellComponent)
        {
            if (cellComponent == null)
            {
                Debug.LogWarning(
                    "InteractWithCell: cellComponent is null."
                );

                return;
            }

            var (x, y, z) =
                cellComponent.GetVirtualIndex();

            TapAwayBoxData cellData =
                PUZZLE_DATA.FirstOrDefault(
                    item =>
                        item.VirtualX == x &&
                        item.VirtualY == y &&
                        item.VirtualZ == z
                );

            if (cellData == null)
            {
                Debug.LogWarning(
                    $"InteractWithCell: No puzzle data found " +
                    $"for index ({x},{y},{z})."
                );

                return;
            }

            bool canMove =
                CanMove(cellData);

            if (canMove)
            {
                ReportFirstCellRemoval();

                RaiseOnCanMove(
                    new TapAwayEventArg
                    {
                        Mono = cellComponent
                    }
                );

                CheckCellsAndOnion();
                return;
            }

            if (_forcedRemoveCount <
                MAX_FORCED_REMOVES)
            {
                _forcedRemoveCount++;

                OnForcedRemoveCountChanged?.Invoke(
                    ForcedRemovesLeft
                );

                Debug.Log(
                    $"TapAway: Mistake fix used on " +
                    $"cell ({x},{y},{z}). " +
                    $"Remaining: {ForcedRemovesLeft}"
                );

                ReportFirstCellRemoval();

                RaiseOnCanMove(
                    new TapAwayEventArg
                    {
                        Mono = cellComponent
                    }
                );

                CheckCellsAndOnion();
                return;
            }

            RaiseOnCanNotMove(
                new TapAwayEventArg
                {
                    Mono = cellComponent
                }
            );
        }

        public static void SetFill(
            Mono_TapAway_Cell cellComponent,
            bool isFilled)
        {
            if (cellComponent == null)
            {
                return;
            }

            var (x, y, z) =
                cellComponent.GetVirtualIndex();

            TapAwayBoxData cell =
                PUZZLE_DATA.FirstOrDefault(
                    item =>
                        item.VirtualX == x &&
                        item.VirtualY == y &&
                        item.VirtualZ == z
                );

            if (cell == null)
            {
                Debug.LogWarning(
                    $"SetFill: No puzzle data found " +
                    $"for index ({x},{y},{z})."
                );

                return;
            }

            cell.IsFilled = isFilled;

            CheckCellsAndOnion();
        }

        #endregion

        #region Timer Control

        private static void ReportFirstCellRemoval()
        {
            if (_firstCellRemovalReported)
            {
                return;
            }

            _firstCellRemovalReported = true;

            OnFirstCellRemoved?.Invoke();

            Debug.Log(
                "TapAway: First cell removed. Timer started."
            );
        }

        #endregion

        #region Reset And Build

        private static void RebuildPuzzle()
        {
            ClearSpawnedCells();

            PUZZLE_DATA.Clear();

            ResetRuntimeState();

            GeneratePuzzleData(
                _puzzleSize
            );

            GenerateMesh();
        }

        private static void ResetRuntimeState()
        {
            _firstCellRemovalReported = false;

            _forcedRemoveCount = 0;

            OnForcedRemoveCountChanged?.Invoke(
                ForcedRemovesLeft
            );

            SetCanPickOnion(false);

            OnPuzzleReset?.Invoke();

            Debug.Log(
                "TapAway: Timer reset requested."
            );
        }

        private static void ClearSpawnedCells()
        {
            if (_parent == null)
            {
                return;
            }

            Mono_TapAway_Cell[] cells =
                _parent.GetComponentsInChildren
                    <Mono_TapAway_Cell>(true);

            HashSet<GameObject> objectsToDestroy =
                new HashSet<GameObject>();

            foreach (
                Mono_TapAway_Cell cell
                in cells)
            {
                if (cell == null)
                {
                    continue;
                }

                Transform objectRoot =
                    cell.transform;

                while (
                    objectRoot.parent != null &&
                    objectRoot.parent != _parent)
                {
                    objectRoot =
                        objectRoot.parent;
                }

                if (objectRoot == _parent)
                {
                    continue;
                }

                objectsToDestroy.Add(
                    objectRoot.gameObject
                );
            }

            foreach (
                GameObject cellObject
                in objectsToDestroy)
            {
                if (cellObject == null)
                {
                    continue;
                }

                cellObject.SetActive(false);
                Object.Destroy(cellObject);
            }
        }

        #endregion

        #region Onion Check

        private static void CheckCellsAndOnion()
        {
            bool allCellsRemoved =
                PUZZLE_DATA.Count > 0 &&
                PUZZLE_DATA.All(
                    item => !item.IsFilled
                );

            SetCanPickOnion(
                allCellsRemoved
            );
        }

        private static void SetCanPickOnion(
            bool canPick)
        {
            if (_canPickOnion == canPick)
            {
                return;
            }

            _canPickOnion = canPick;

            OnCanPickOnionChanged?.Invoke(
                _canPickOnion
            );
        }

        #endregion

        #region Puzzle Data Generation

        private static void GeneratePuzzleData(
            int size)
        {
            _realSize =
                size * 2 + 1;

            if (_realSize > MAX_SIZE)
            {
                throw new Exception(
                    "Invalid puzzle size."
                );
            }

            PopulateAllData();
            PopulateDirections();
        }

        private static void PopulateAllData()
        {
            int offset =
                (_realSize - 1) / 2;

            for (
                int x = 0;
                x < _realSize;
                x++)
            {
                for (
                    int y = 0;
                    y < _realSize;
                    y++)
                {
                    for (
                        int z = 0;
                        z < _realSize;
                        z++)
                    {
                        TapAwayBoxData data =
                            new TapAwayBoxData
                            {
                                IsFilled = true,

                                VirtualX =
                                    x - offset,

                                VirtualY =
                                    y - offset,

                                VirtualZ =
                                    z - offset,

                                Direction =
                                    TapAwayDirection.None
                            };

                        bool isCenter =
                            data.VirtualX == 0 &&
                            data.VirtualY == 0 &&
                            data.VirtualZ == 0;

                        if (isCenter)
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
            for (
                int index = 0;
                index < PUZZLE_DATA.Count;
                index++)
            {
                TapAwayBoxData data =
                    PUZZLE_DATA[index];

                if (data.IsCenter)
                {
                    continue;
                }

                do
                {
                    data.Direction =
                        GenerateRandomDirection();
                }
                while (!Validate(data));
            }
        }

        private static TapAwayDirection
            GenerateRandomDirection()
        {
            return (TapAwayDirection)
                Random.Range(1, 7);
        }

        private static bool Validate(
            TapAwayBoxData data)
        {
            if (!ValidateUpDown(
                    data.VirtualX,
                    data.VirtualZ))
            {
                return false;
            }

            if (!ValidateLeftRight(
                    data.VirtualY,
                    data.VirtualZ))
            {
                return false;
            }

            return ValidateForwardBackward(
                data.VirtualX,
                data.VirtualY
            );
        }

        private static bool ValidateUpDown(
            int x,
            int z)
        {
            List<TapAwayBoxData> cells =
                PUZZLE_DATA
                    .Where(
                        item =>
                            item.VirtualZ == z &&
                            item.VirtualX == x
                    )
                    .ToList();

            List<TapAwayBoxData> upCells =
                cells
                    .Where(
                        item =>
                            item.Direction ==
                            TapAwayDirection.Up
                    )
                    .ToList();

            List<TapAwayBoxData> downCells =
                cells
                    .Where(
                        item =>
                            item.Direction ==
                            TapAwayDirection.Down
                    )
                    .ToList();

            if (
                !upCells.Any() ||
                !downCells.Any())
            {
                return true;
            }

            return
                downCells.Max(
                    item => item.VirtualY
                )
                <
                upCells.Min(
                    item => item.VirtualY
                );
        }

        private static bool ValidateLeftRight(
            int y,
            int z)
        {
            List<TapAwayBoxData> cells =
                PUZZLE_DATA
                    .Where(
                        item =>
                            item.VirtualZ == z &&
                            item.VirtualY == y
                    )
                    .ToList();

            List<TapAwayBoxData> leftCells =
                cells
                    .Where(
                        item =>
                            item.Direction ==
                            TapAwayDirection.Left
                    )
                    .ToList();

            List<TapAwayBoxData> rightCells =
                cells
                    .Where(
                        item =>
                            item.Direction ==
                            TapAwayDirection.Right
                    )
                    .ToList();

            if (
                !leftCells.Any() ||
                !rightCells.Any())
            {
                return true;
            }

            return
                rightCells.Max(
                    item => item.VirtualX
                )
                <
                leftCells.Min(
                    item => item.VirtualX
                );
        }

        private static bool
            ValidateForwardBackward(
                int x,
                int y)
        {
            List<TapAwayBoxData> cells =
                PUZZLE_DATA
                    .Where(
                        item =>
                            item.VirtualX == x &&
                            item.VirtualY == y
                    )
                    .ToList();

            bool hasForward =
                cells.Any(
                    item =>
                        item.Direction ==
                        TapAwayDirection.Forward
                );

            bool hasBackward =
                cells.Any(
                    item =>
                        item.Direction ==
                        TapAwayDirection.Backward
                );

            return
                !hasForward ||
                !hasBackward;
        }

        #endregion

        #region Mesh Generation

        private static void GenerateMesh()
        {
            if (
                _parent == null ||
                _cellPrefab == null)
            {
                return;
            }

            int offset =
                (_realSize - 1) / 2;

            for (
                int x = -offset;
                x <= offset;
                x++)
            {
                for (
                    int y = -offset;
                    y <= offset;
                    y++)
                {
                    for (
                        int z = -offset;
                        z <= offset;
                        z++)
                    {
                        TapAwayBoxData cell =
                            PUZZLE_DATA.First(
                                item =>
                                    item.VirtualX == x &&
                                    item.VirtualY == y &&
                                    item.VirtualZ == z
                            );

                        if (!cell.IsFilled)
                        {
                            continue;
                        }

                        Vector3 spawnPosition =
                            new Vector3(
                                cell.VirtualX *
                                _cellDistance +
                                _parent.position.x,

                                cell.VirtualY *
                                _cellDistance +
                                _parent.position.y,

                                cell.VirtualZ *
                                _cellDistance +
                                _parent.position.z
                            );

                        Quaternion spawnRotation =
                            GetDirectionAsQuaternion(
                                cell.Direction
                            );

                        GameObject mesh =
                            SpawnObject(
                                spawnPosition,
                                spawnRotation
                            );

                        mesh.name =
                            $"Cell ({x},{y},{z})";

                        Mono_TapAway_Cell mono =
                            mesh.GetComponent
                                <Mono_TapAway_Cell>();

                        if (mono == null)
                        {
                            Debug.LogError(
                                "Manager_TapAway: Cell prefab " +
                                "does not contain Mono_TapAway_Cell."
                            );

                            continue;
                        }

                        mono.SetVirtualIndex(
                            x,
                            y,
                            z
                        );
                    }
                }
            }
        }

        private static Quaternion
            GetDirectionAsQuaternion(
                TapAwayDirection direction)
        {
            return direction switch
            {
                TapAwayDirection.Down =>
                    Quaternion.Euler(
                        180f,
                        0f,
                        0f
                    ),

                TapAwayDirection.Left =>
                    Quaternion.Euler(
                        0f,
                        0f,
                        -90f
                    ),

                TapAwayDirection.Right =>
                    Quaternion.Euler(
                        0f,
                        0f,
                        90f
                    ),

                TapAwayDirection.Forward =>
                    Quaternion.Euler(
                        90f,
                        0f,
                        0f
                    ),

                TapAwayDirection.Backward =>
                    Quaternion.Euler(
                        -90f,
                        0f,
                        0f
                    ),

                _ =>
                    Quaternion.identity
            };
        }

        private static GameObject SpawnObject(
            Vector3 position,
            Quaternion rotation)
        {
            GameObject newObject =
                Object.Instantiate(
                    _cellPrefab
                );

            newObject.transform.SetParent(
                _parent,
                false
            );

            newObject.transform.position =
                position;

            newObject.transform.rotation =
                rotation;

            return newObject;
        }

        #endregion

        #region Movement Check

        private static bool CanMove(
            TapAwayBoxData cell)
        {
            if (
                cell.Direction ==
                TapAwayDirection.None)
            {
                return false;
            }

            switch (cell.Direction)
            {
                case TapAwayDirection.Up:
                    return !PUZZLE_DATA
                        .Where(
                            item =>
                                item.VirtualX ==
                                cell.VirtualX &&
                                item.VirtualZ ==
                                cell.VirtualZ &&
                                item.VirtualY >
                                cell.VirtualY
                        )
                        .Any(
                            item => item.IsFilled
                        );

                case TapAwayDirection.Down:
                    return !PUZZLE_DATA
                        .Where(
                            item =>
                                item.VirtualX ==
                                cell.VirtualX &&
                                item.VirtualZ ==
                                cell.VirtualZ &&
                                item.VirtualY <
                                cell.VirtualY
                        )
                        .Any(
                            item => item.IsFilled
                        );

                case TapAwayDirection.Right:
                    return !PUZZLE_DATA
                        .Where(
                            item =>
                                item.VirtualY ==
                                cell.VirtualY &&
                                item.VirtualZ ==
                                cell.VirtualZ &&
                                item.VirtualX <
                                cell.VirtualX
                        )
                        .Any(
                            item => item.IsFilled
                        );

                case TapAwayDirection.Left:
                    return !PUZZLE_DATA
                        .Where(
                            item =>
                                item.VirtualY ==
                                cell.VirtualY &&
                                item.VirtualZ ==
                                cell.VirtualZ &&
                                item.VirtualX >
                                cell.VirtualX
                        )
                        .Any(
                            item => item.IsFilled
                        );

                case TapAwayDirection.Forward:
                    return !PUZZLE_DATA
                        .Where(
                            item =>
                                item.VirtualX ==
                                cell.VirtualX &&
                                item.VirtualY ==
                                cell.VirtualY &&
                                item.VirtualZ >
                                cell.VirtualZ
                        )
                        .Any(
                            item => item.IsFilled
                        );

                case TapAwayDirection.Backward:
                    return !PUZZLE_DATA
                        .Where(
                            item =>
                                item.VirtualX ==
                                cell.VirtualX &&
                                item.VirtualY ==
                                cell.VirtualY &&
                                item.VirtualZ <
                                cell.VirtualZ
                        )
                        .Any(
                            item => item.IsFilled
                        );

                default:
                    throw new
                        ArgumentOutOfRangeException();
            }
        }

        #endregion

        #region Events

        public static event Action<TapAwayEventArg>
            OnCanMove;

        public static void RaiseOnCanMove(
            TapAwayEventArg argument)
        {
            if (ApplicationManager.IsExiting)
            {
                return;
            }

            OnCanMove?.Invoke(argument);
        }

        public static event Action<TapAwayEventArg>
            OnCanNotMove;

        public static void RaiseOnCanNotMove(
            TapAwayEventArg argument)
        {
            if (ApplicationManager.IsExiting)
            {
                return;
            }

            OnCanNotMove?.Invoke(argument);
        }

        #endregion
    }
}