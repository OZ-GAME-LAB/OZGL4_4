using UnityEngine;

internal readonly struct BlackjackTableLayout
{
    internal Rect DealerHand { get; }
    internal Rect PlayerHand { get; }
    internal Rect SummonPreview { get; }
    internal Rect Actions { get; }
    internal float HandLabelHeight { get; }

    internal BlackjackTableLayout(Vector2 viewport, float artAspect, bool resolved)
    {
        // The table sprite fills the camera by cropping around its center. Use the same
        // fit here so the cards stay inside the felt when the Game view changes aspect.
        float imageWidth = Mathf.Max(viewport.x, viewport.y * artAspect);
        float imageHeight = imageWidth / artAspect;
        float imageTop = (viewport.y - imageHeight) / 2;
        float inset = Mathf.Max(12, (viewport.x - imageWidth) / 2 + 0.06f * imageWidth);
        float top = Mathf.Max(62, imageTop + 0.155f * imageHeight);
        float bottom = Mathf.Min(viewport.y - 30, imageTop + 0.89f * imageHeight);
        float available = Mathf.Max(0, bottom - top);
        float gap = Mathf.Min(10, available * 0.026f);
        float label = Mathf.Min(24, available * 0.075f);
        float action = Mathf.Min(38, available * 0.125f);
        float preview = resolved ? Mathf.Min(40, available * 0.14f) : 0;
        float cardHeight = Mathf.Min(150, (available - 2 * (label + gap) - action - (resolved ? preview + gap : 0)) / 2);
        float handHeight = label + cardHeight;
        float contentHeight = 2 * (handHeight + gap) + action + (resolved ? preview + gap : 0);
        float y = top + (available - contentHeight) / 2;
        float width = viewport.x - 2 * inset;

        HandLabelHeight = label;
        DealerHand = new Rect(inset, y, width, handHeight);
        PlayerHand = new Rect(inset, DealerHand.yMax + gap, width, handHeight);
        SummonPreview = new Rect(inset, PlayerHand.yMax + gap, width, preview);
        Actions = new Rect(inset, resolved ? SummonPreview.yMax + gap : PlayerHand.yMax + gap, width, action);
    }
}
