using UnityEngine;

namespace PinFootball.Core
{
    public class BoardSetup : MonoBehaviour
    {
        [Header("Board Dimensions")]
        [SerializeField] private float boardWidth = 14f;
        [SerializeField] private float boardHeight = 8.5f;
        [SerializeField] private float wallThickness = 0.3f;

        [Header("Goal Settings")]
        [SerializeField] private float goalWidth = 2.5f;
        [SerializeField] private float goalDepth = 0.8f;

        [Header("Nails")]
        [SerializeField] private float nailRadius = 0.12f;

        [Header("Prefabs / Materials")]
        [SerializeField] private PhysicsMaterial2D wallPhysicsMaterial;
        [SerializeField] private PhysicsMaterial2D goalPhysicsMaterial;
        [SerializeField] private Color woodColor = new Color(0.52f, 0.32f, 0.16f);
        [SerializeField] private Color lineColor = new Color(0.93f, 0.84f, 0.62f);
        [SerializeField] private Color goalColor = new Color(0.18f, 0.12f, 0.08f);

        public float BoardWidth => boardWidth;
        public float BoardHeight => boardHeight;
        public float HalfWidth => boardWidth * 0.5f;
        public float HalfHeight => boardHeight * 0.5f;
        public float NailRadius => nailRadius;
        public float GoalWidth => goalWidth;

        public GameObject GoalTop { get; private set; }
        public GameObject GoalBottom { get; private set; }
        public GameObject GoalLeft { get; private set; }
        public GameObject GoalRight { get; private set; }
        public Vector2 LeftGoalCenter => new Vector2(-HalfWidth - goalDepth * 0.5f, 0f);
        public Vector2 RightGoalCenter => new Vector2(HalfWidth + goalDepth * 0.5f, 0f);

        public void BuildBoard()
        {
            EnsureMaterials();
            ClearChildren();
            BuildSurface();
            BuildWalls();
            BuildGoals();
            BuildFieldLines();
        }

        private void EnsureMaterials()
        {
            if (wallPhysicsMaterial == null)
            {
                wallPhysicsMaterial = new PhysicsMaterial2D("BoardWall")
                {
                    bounciness = 0.82f,
                    friction = 0.12f
                };
            }

            if (goalPhysicsMaterial == null)
            {
                goalPhysicsMaterial = new PhysicsMaterial2D("GoalPost")
                {
                    bounciness = 0.72f,
                    friction = 0.16f
                };
            }
        }

        private void ClearChildren()
        {
            for (int i = transform.childCount - 1; i >= 0; i--)
            {
                var child = transform.GetChild(i);
                if (Application.isPlaying)
                    Destroy(child.gameObject);
                else
                    DestroyImmediate(child.gameObject);
            }
        }

        private void BuildSurface()
        {
            var board = CreateRectVisual("Wooden_Field", Vector2.zero, new Vector2(boardWidth, boardHeight), woodColor, -10);
            board.transform.SetParent(transform);
            board.tag = "Untagged";

            for (int i = 0; i < 9; i++)
            {
                float x = Mathf.Lerp(-HalfWidth, HalfWidth, i / 8f);
                var stripColor = Color.Lerp(woodColor, new Color(0.62f, 0.38f, 0.18f), i % 2 == 0 ? 0.18f : 0.02f);
                CreateRectVisual($"Wood_Grain_{i}", new Vector2(x, 0f), new Vector2(boardWidth / 18f, boardHeight), stripColor, -9)
                    .transform.SetParent(transform);
            }
        }

        private void BuildWalls()
        {
            float hw = HalfWidth;
            float hh = HalfHeight;
            float t = wallThickness;
            float gw = goalWidth;

            CreateWall("Wall_Top", new Vector2(0f, hh + t * 0.5f), new Vector2(boardWidth + t * 2f, t));
            CreateWall("Wall_Bottom", new Vector2(0f, -hh - t * 0.5f), new Vector2(boardWidth + t * 2f, t));

            float sideLen = (boardHeight - gw) * 0.5f;
            float sideCenter = hh - sideLen * 0.5f;
            CreateWall("Wall_Left_Top", new Vector2(-hw - t * 0.5f, sideCenter), new Vector2(t, sideLen));
            CreateWall("Wall_Left_Bottom", new Vector2(-hw - t * 0.5f, -sideCenter), new Vector2(t, sideLen));
            CreateWall("Wall_Right_Top", new Vector2(hw + t * 0.5f, sideCenter), new Vector2(t, sideLen));
            CreateWall("Wall_Right_Bottom", new Vector2(hw + t * 0.5f, -sideCenter), new Vector2(t, sideLen));
        }

        private GameObject CreateWall(string name, Vector2 position, Vector2 size)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform);
            go.transform.position = position;
            go.layer = LayerMask.NameToLayer("Wall");
            go.tag = "Wall";

            var col = go.AddComponent<BoxCollider2D>();
            col.size = Vector2.one;
            if (wallPhysicsMaterial != null) col.sharedMaterial = wallPhysicsMaterial;

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = CreateSolidSprite();
            sr.color = goalColor;
            sr.sortingLayerName = "Gameplay";
            go.transform.localScale = new Vector3(size.x, size.y, 1f);

            return go;
        }

        private void BuildGoals()
        {
            float hw = HalfWidth;
            float gw = goalWidth;
            float gd = goalDepth;

            GoalLeft = BuildGoalBox("Goal_Left", new Vector2(-hw - gd * 0.5f, 0f), gw, gd, 0);
            GoalRight = BuildGoalBox("Goal_Right", new Vector2(hw + gd * 0.5f, 0f), gw, gd, 1);
            GoalBottom = GoalLeft;
            GoalTop = GoalRight;
        }

        private GameObject BuildGoalBox(string name, Vector2 center, float width, float depth, int defendingTeamIndex)
        {
            var root = new GameObject(name);
            root.transform.SetParent(transform);
            root.transform.position = center;
            root.tag = "Goal";

            float xSign = defendingTeamIndex == 0 ? -1f : 1f;

            CreateWall(name + "_PostTop", center + new Vector2(0f, width * 0.5f + wallThickness * 0.5f),
                new Vector2(depth, wallThickness));
            CreateWall(name + "_PostBottom", center + new Vector2(0f, -width * 0.5f - wallThickness * 0.5f),
                new Vector2(depth, wallThickness));
            CreateWall(name + "_Back", center + new Vector2(xSign * depth * 0.5f, 0f),
                new Vector2(wallThickness, width + wallThickness * 2f));

            // Trigger zone
            var triggerGo = new GameObject(name + "_Trigger");
            triggerGo.transform.SetParent(root.transform);
            triggerGo.transform.localPosition = Vector3.zero;

            var col = triggerGo.AddComponent<BoxCollider2D>();
            col.size = new Vector2(depth * 0.8f, width * 0.9f);
            col.isTrigger = true;

            var detector = triggerGo.AddComponent<PinFootball.Gameplay.GoalDetector>();
            detector.TeamIndex = defendingTeamIndex;

            return root;
        }

        private void BuildFieldLines()
        {
            CreateRectVisual("Center_Line", Vector2.zero, new Vector2(0.045f, boardHeight), lineColor, -6)
                .transform.SetParent(transform);

            CreateCircleLine("Center_Circle", Vector2.zero, 1.25f, lineColor);
            CreatePenaltyBox("Penalty_Left", -1f);
            CreatePenaltyBox("Penalty_Right", 1f);
        }

        private void CreatePenaltyBox(string name, float xSign)
        {
            float x = xSign * (HalfWidth - 1.15f);
            CreateRectVisual(name + "_Back", new Vector2(x, 0f), new Vector2(0.04f, 3.4f), lineColor, -6)
                .transform.SetParent(transform);
            CreateRectVisual(name + "_Top", new Vector2(xSign * (HalfWidth - 0.58f), 1.7f), new Vector2(1.15f, 0.04f), lineColor, -6)
                .transform.SetParent(transform);
            CreateRectVisual(name + "_Bottom", new Vector2(xSign * (HalfWidth - 0.58f), -1.7f), new Vector2(1.15f, 0.04f), lineColor, -6)
                .transform.SetParent(transform);
        }

        private GameObject CreateRectVisual(string name, Vector2 position, Vector2 size, Color color, int sortingOrder)
        {
            var go = new GameObject(name);
            go.transform.position = position;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = CreateSolidSprite();
            sr.color = color;
            sr.sortingLayerName = "Board";
            sr.sortingOrder = sortingOrder;
            go.transform.localScale = new Vector3(size.x, size.y, 1f);
            return go;
        }

        private void CreateCircleLine(string name, Vector2 center, float radius, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform);
            go.transform.position = center;
            var line = go.AddComponent<LineRenderer>();
            line.useWorldSpace = false;
            line.loop = true;
            line.positionCount = 80;
            line.startWidth = 0.045f;
            line.endWidth = 0.045f;
            line.material = new Material(Shader.Find("Sprites/Default"));
            line.startColor = color;
            line.endColor = color;
            line.sortingLayerName = "Board";
            line.sortingOrder = -5;

            for (int i = 0; i < line.positionCount; i++)
            {
                float angle = i / (float)line.positionCount * Mathf.PI * 2f;
                line.SetPosition(i, new Vector3(Mathf.Cos(angle) * radius, Mathf.Sin(angle) * radius, 0f));
            }
        }

        private static Sprite CreateSolidSprite()
        {
            var tex = new Texture2D(1, 1);
            tex.SetPixel(0, 0, Color.white);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 1f);
        }

        public static Sprite CreateCircleSprite(int resolution = 64)
        {
            var tex = new Texture2D(resolution, resolution);
            var pixels = new Color[resolution * resolution];
            Vector2 center = new Vector2(resolution * 0.5f, resolution * 0.5f);
            float radius = resolution * 0.48f;
            for (int i = 0; i < pixels.Length; i++)
            {
                int x = i % resolution;
                int y = i / resolution;
                pixels[i] = Vector2.Distance(new Vector2(x, y), center) <= radius ? Color.white : Color.clear;
            }
            tex.SetPixels(pixels);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, resolution, resolution), new Vector2(0.5f, 0.5f), resolution);
        }
    }
}
