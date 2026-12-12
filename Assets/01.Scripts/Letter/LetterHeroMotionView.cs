using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Sprites;
using UnityEngine.UI;

/// <summary>Image에 들어온 그림을 격자로 나눠 숨쉬기, 고개, 머리카락과 리본, 눈 깜빡임을 만든다.</summary>
[RequireComponent(typeof(Image))]
public class LetterHeroMotionView : BaseMeshEffect
{
    private struct SwayWeight
    {
        public int Vertex;
        public int Part;
        public float Along;
        public float Weight;
    }

    private struct BlinkDrop
    {
        public int Vertex;
        public float Distance;
    }

    private const float LID_STRETCH = 1f;
    private const float LID_DROP = 0.85f;

    [SerializeField] private LetterHeroMotion _motion;

    // 그림이 멈춰 있을 때의 위치로만 정해지는 값이라 한 번만 계산한다.
    private readonly List<SwayWeight> _swayWeights = new();
    private readonly List<BlinkDrop> _blinkDrops = new();
    private float[] _headWeights = System.Array.Empty<float>();
    private float[] _breathWeights = System.Array.Empty<float>();
    private Vector2[] _rest = System.Array.Empty<Vector2>();
    private Vector2[] _moved = System.Array.Empty<Vector2>();
    private Image _image;
    private int _columns;
    private int _rows;
    private float _time;
    private float _nextBlink;
    private float _blinkStart = float.NegativeInfinity;

    protected override void Awake()
    {
        base.Awake();
        _image = GetComponent<Image>();
        if (_motion != null) BuildGrid();
    }

    private void Update()
    {
        if (_motion == null || _image.sprite == null) return;

        _time += Time.deltaTime;
        if (_time >= _nextBlink)
        {
            _blinkStart = _time;
            _nextBlink = _time + Random.Range(_motion.blinkInterval.x, _motion.blinkInterval.y);
        }
        _image.SetVerticesDirty();
    }

    public override void ModifyMesh(VertexHelper helper)
    {
        if (!IsActive() || _rest.Length == 0 || _image.sprite == null) return;

        Deform();

        Rect rect = _image.rectTransform.rect;
        Vector4 uv = DataUtility.GetOuterUV(_image.sprite);
        Vector2 size = _motion.referenceSize;
        Vector2 scale = rect.size / size;
        Vector2 uvScale = new Vector2(uv.z - uv.x, uv.w - uv.y) / size;
        Color32 color = _image.color;
        helper.Clear();
        for (int i = 0; i < _rest.Length; i++)
        {
            helper.AddVert(
                new Vector3(rect.xMin + _moved[i].x * scale.x, rect.yMax - _moved[i].y * scale.y),
                color,
                new Vector2(uv.x + _rest[i].x * uvScale.x, uv.w - _rest[i].y * uvScale.y));
        }

        for (int row = 0; row < _rows; row++)
        {
            for (int column = 0; column < _columns; column++)
            {
                int topLeft = row * (_columns + 1) + column;
                int bottomLeft = topLeft + _columns + 1;
                helper.AddTriangle(topLeft, topLeft + 1, bottomLeft + 1);
                helper.AddTriangle(bottomLeft + 1, bottomLeft, topLeft);
            }
        }
    }

    private void BuildGrid()
    {
        Vector2 size = _motion.referenceSize;
        _columns = Mathf.CeilToInt(size.x / _motion.cellSize);
        _rows = Mathf.CeilToInt(size.y / _motion.cellSize);
        _rest = new Vector2[(_columns + 1) * (_rows + 1)];
        _moved = new Vector2[_rest.Length];
        _headWeights = new float[_rest.Length];
        _breathWeights = new float[_rest.Length];
        _swayWeights.Clear();
        _blinkDrops.Clear();

        for (int i = 0; i < _rest.Length; i++)
        {
            var point = new Vector2(i % (_columns + 1) * size.x / _columns, i / (_columns + 1) * size.y / _rows);
            _rest[i] = point;
            _headWeights[i] = Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(_motion.headFull, _motion.headNone, point.y));
            _breathWeights[i] = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(_motion.breathBottom, _motion.breathTop, point.y));
            foreach (LetterEyePart eye in _motion.eyes) AddBlinkDrop(i, eye, point);
            for (int part = 0; part < _motion.parts.Length; part++) AddSwayWeight(i, part, point);
        }
    }

    private void AddSwayWeight(int vertex, int partIndex, Vector2 point)
    {
        LetterSwayPart part = _motion.parts[partIndex];
        Vector2 axis = part.tip - part.anchor;
        float along = Mathf.Clamp01(Vector2.Dot(point - part.anchor, axis) / axis.sqrMagnitude);
        float distance = Vector2.Distance(point, part.anchor + axis * along);
        float weight = Mathf.SmoothStep(1f, 0f, distance / part.radius) * along * Mathf.Sqrt(along);
        if (weight > 0.001f)
            _swayWeights.Add(new SwayWeight { Vertex = vertex, Part = partIndex, Along = along, Weight = weight });
    }

    /// <summary>윗눈꺼풀을 아래 눈꺼풀까지 끌어내린다. 속눈썹이 감은 눈의 선이 된다.</summary>
    private void AddBlinkDrop(int vertex, LetterEyePart eye, Vector2 point)
    {
        float top = eye.center.y - eye.halfSize.y;
        float bottom = eye.center.y + eye.halfSize.y;
        float lidTop = top - eye.halfSize.y * LID_STRETCH;
        float side = Mathf.Abs(point.x - eye.center.x) / eye.halfSize.x;
        if (side >= 1.4f || point.y >= bottom || point.y <= lidTop) return;

        float across = Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(0.8f, 1.4f, side));
        float distance = point.y >= top ? bottom - point.y : Mathf.InverseLerp(lidTop, top, point.y) * (bottom - top);
        _blinkDrops.Add(new BlinkDrop { Vertex = vertex, Distance = distance * LID_DROP * across });
    }

    private void Deform()
    {
        System.Array.Copy(_rest, _moved, _rest.Length);

        float closed = Mathf.Clamp01(1.4f * Mathf.Sin(Mathf.PI * Mathf.Clamp01((_time - _blinkStart) / _motion.blinkDuration)));
        if (closed > 0f)
        {
            foreach (BlinkDrop drop in _blinkDrops) _moved[drop.Vertex].y += drop.Distance * closed;
        }

        foreach (SwayWeight sway in _swayWeights)
        {
            LetterSwayPart part = _motion.parts[sway.Part];
            Vector2 axis = (part.tip - part.anchor).normalized;
            float angle = _time * 2f * Mathf.PI / part.period - sway.Along * part.lag + sway.Part;

            // 한 박자로만 흔들리면 기계처럼 보여서 느린 물결을 섞는다.
            float wave = Mathf.Sin(angle) * 0.7f + Mathf.Sin(angle * 0.43f + sway.Part) * 0.3f;
            _moved[sway.Vertex] += new Vector2(-axis.y, axis.x) * (wave * part.amplitude * sway.Weight);
        }

        float turn = Mathf.Sin(_time * 0.9f) * 0.6f + Mathf.Sin(_time * 0.37f + 1f) * 0.4f;
        float nod = Mathf.Sin(_time * 0.61f + 2f);
        float radians = turn * _motion.headAngle * Mathf.Deg2Rad;
        float cos = Mathf.Cos(radians);
        float sin = Mathf.Sin(radians);
        float breath = (1f - Mathf.Cos(_time * 2f * Mathf.PI / _motion.breathPeriod)) * 0.5f * _motion.breathHeight;

        var shift = new Vector2(turn * _motion.headShift.x, nod * _motion.headShift.y);

        for (int i = 0; i < _moved.Length; i++)
        {
            Vector2 point = _moved[i];
            float head = _headWeights[i];
            if (head > 0f)
            {
                Vector2 arm = point - _motion.neck;
                var turned = new Vector2(arm.x * cos - arm.y * sin, arm.x * sin + arm.y * cos);
                point += (turned - arm + shift) * head;
            }

            point.y -= breath * _breathWeights[i];
            _moved[i] = point;
        }
    }
}
