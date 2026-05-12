using System.Collections.Generic;
using UnityEngine;
using PinFootball.Core;

namespace PinFootball.Gameplay
{
    public class FormationManager : MonoBehaviour
    {
        [SerializeField] private string selectedFormation = "4-4-2";
        [SerializeField] private GameObject nailPrefab;
        [SerializeField] private float nailRadius = 0.14f;
        [SerializeField] private float minSpacing = 0.58f;
        [SerializeField] private PhysicsMaterial2D nailPhysicsMaterial;

        private static readonly Color[] TeamColors =
        {
            new Color(0.1f, 0.42f, 0.95f),
            new Color(0.95f, 0.18f, 0.16f)
        };

        private readonly List<Nail>[] _teamNails = { new List<Nail>(), new List<Nail>() };
        private BoardSetup _board;

        public IReadOnlyList<Nail> GetTeamNails(int teamIndex) => _teamNails[Mathf.Clamp(teamIndex, 0, 1)];

        public List<Nail>[] PlaceFormations(BoardSetup board, string formationName = null)
        {
            _board = board != null ? board : ObjectLookup.First<BoardSetup>();
            selectedFormation = string.IsNullOrWhiteSpace(formationName) ? selectedFormation : formationName;
            nailRadius = _board != null ? Mathf.Max(nailRadius, _board.NailRadius) : nailRadius;

            EnsureMaterial();
            ClearNails();

            Vector2[] localPositions = GenerateFormation(selectedFormation);
            for (int team = 0; team < 2; team++)
            {
                foreach (var localPos in localPositions)
                {
                    Vector2 worldPos = MirrorForTeam(localPos, team);
                    PlaceNail(worldPos, team);
                }
            }

            return _teamNails;
        }

        public Vector2[] GenerateFormation(string formationName)
        {
            int[] rows = ParseRows(formationName);
            var positions = new List<Vector2> { new Vector2(0.65f, 0f) };

            float backX = 1.45f;
            float frontX = 5.25f;
            float maxHeight = _board != null ? _board.BoardHeight * 0.76f : 6.2f;
            float rowStep = rows.Length <= 1 ? 0f : (frontX - backX) / (rows.Length - 1);

            for (int r = 0; r < rows.Length; r++)
            {
                int count = rows[r];
                float x = backX + rowStep * r;
                float height = Mathf.Lerp(maxHeight * 0.62f, maxHeight, r / Mathf.Max(1f, rows.Length - 1f));
                for (int i = 0; i < count; i++)
                {
                    float y = count == 1 ? 0f : Mathf.Lerp(-height * 0.5f, height * 0.5f, i / (float)(count - 1));
                    positions.Add(new Vector2(x, y));
                }
            }

            return ResolveOverlaps(positions).ToArray();
        }

        private int[] ParseRows(string formationName)
        {
            switch ((formationName ?? string.Empty).Trim())
            {
                case "4-3-3": return new[] { 4, 3, 3 };
                case "3-5-2": return new[] { 3, 5, 2 };
                case "4-2-3-1": return new[] { 4, 2, 3, 1 };
                case "5-3-2": return new[] { 5, 3, 2 };
                case "3-4-3": return new[] { 3, 4, 3 };
                default: return new[] { 4, 4, 2 };
            }
        }

        private List<Vector2> ResolveOverlaps(List<Vector2> positions)
        {
            for (int i = 0; i < positions.Count; i++)
            {
                for (int j = i + 1; j < positions.Count; j++)
                {
                    if (Vector2.Distance(positions[i], positions[j]) >= minSpacing)
                        continue;

                    Vector2 away = (positions[j] - positions[i]).normalized;
                    if (away.sqrMagnitude < 0.01f) away = Vector2.right;
                    positions[j] += away * minSpacing;
                }
            }
            return positions;
        }

        private Vector2 MirrorForTeam(Vector2 localPos, int team)
        {
            float sign = team == 0 ? -1f : 1f;
            return new Vector2(localPos.x * sign, localPos.y);
        }

        private Nail PlaceNail(Vector2 position, int team)
        {
            GameObject go = nailPrefab != null
                ? Instantiate(nailPrefab, position, Quaternion.identity, transform)
                : CreateNailGameObject(position);

            go.name = $"Nail_T{team}_{_teamNails[team].Count}";
            go.layer = LayerMask.NameToLayer("Nail");
            go.tag = "Nail";

            var nail = go.GetComponent<Nail>() ?? go.AddComponent<Nail>();
            nail.Configure(team, nailRadius, TeamColors[team]);
            _teamNails[team].Add(nail);
            return nail;
        }

        private GameObject CreateNailGameObject(Vector2 pos)
        {
            var go = new GameObject("Nail");
            go.transform.SetParent(transform);
            go.transform.position = pos;

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = BoardSetup.CreateCircleSprite();
            sr.color = Color.white;
            sr.sortingLayerName = "Gameplay";
            sr.sortingOrder = 3;

            var col = go.AddComponent<CircleCollider2D>();
            col.radius = 0.5f;
            col.sharedMaterial = nailPhysicsMaterial;

            go.transform.localScale = Vector3.one * (nailRadius * 2f);
            return go;
        }

        private void EnsureMaterial()
        {
            if (nailPhysicsMaterial != null) return;
            nailPhysicsMaterial = new PhysicsMaterial2D("NailBounce")
            {
                bounciness = 0.88f,
                friction = 0.06f
            };
        }

        private void ClearNails()
        {
            for (int t = 0; t < _teamNails.Length; t++)
            {
                foreach (var nail in _teamNails[t])
                {
                    if (nail == null) continue;
                    if (Application.isPlaying)
                        Destroy(nail.gameObject);
                    else
                        DestroyImmediate(nail.gameObject);
                }
                _teamNails[t].Clear();
            }
        }
    }

    [RequireComponent(typeof(CircleCollider2D))]
    public class Nail : MonoBehaviour
    {
        public int TeamIndex { get; private set; }

        private SpriteRenderer _renderer;
        private CircleCollider2D _collider;

        private void Awake()
        {
            _renderer = GetComponent<SpriteRenderer>();
            _collider = GetComponent<CircleCollider2D>();
        }

        public void Configure(int teamIndex, float radius, Color color)
        {
            TeamIndex = teamIndex;
            if (_renderer == null) _renderer = GetComponent<SpriteRenderer>();
            if (_collider == null) _collider = GetComponent<CircleCollider2D>();

            if (_renderer != null)
            {
                _renderer.color = color;
                _renderer.sortingLayerName = "Gameplay";
                _renderer.sortingOrder = 4;
            }

            if (_collider != null)
                _collider.radius = 0.5f;

            transform.localScale = Vector3.one * (radius * 2f);
        }
    }
}
