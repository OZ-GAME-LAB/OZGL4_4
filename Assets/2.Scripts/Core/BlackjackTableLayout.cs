using UnityEngine;

internal readonly struct BlackjackTableLayout
{
    // The first 10% of each table texture is scenery above the wooden rail.
    private const float FrameTopFraction = 0.10f;

    internal Rect DealerHand { get; }
    internal Rect PlayerHand { get; }
    internal Rect SummonPreview { get; }
    internal Rect Actions { get; }
    internal float HandLabelHeight { get; }

    internal BlackjackTableLayout(Vector2 viewport, Rect felt, bool resolved, float minTop)
    {
        float top = Mathf.Max(minTop, felt.yMin);
        float bottom = Mathf.Min(viewport.y - 30, felt.yMax);
        float available = Mathf.Max(0, bottom - top);
        float gap = Mathf.Min(10, available * 0.026f);
        float label = Mathf.Min(24, available * 0.075f);
        float action = Mathf.Min(38, available * 0.125f);
        float preview = resolved ? Mathf.Min(40, available * 0.14f) : 0;
        float cardHeight = Mathf.Min(150, (available - 2 * (label + gap) - action - (resolved ? preview + gap : 0)) / 2);
        float handHeight = label + cardHeight;
        float contentHeight = 2 * (handHeight + gap) + action + (resolved ? preview + gap : 0);
        float y = top + (available - contentHeight) / 2;
        float width = felt.width;

        HandLabelHeight = label;
        DealerHand = new Rect(felt.x, y, width, handHeight);
        PlayerHand = new Rect(felt.x, DealerHand.yMax + gap, width, handHeight);
        SummonPreview = new Rect(felt.x, PlayerHand.yMax + gap, width, preview);
        Actions = new Rect(felt.x, resolved ? SummonPreview.yMax + gap : PlayerHand.yMax + gap, width, action);
    }

    internal static Rect ImageBounds(Vector2 viewport, float artAspect, float? frameTop)
    {
        if (!frameTop.HasValue)
        {
            float height = Mathf.Max(viewport.y, viewport.x / artAspect);
            float width = height * artAspect;
            return new Rect((viewport.x - width) / 2f, (viewport.y - height) / 2f, width, height);
        }

        float frameAreaTop = Mathf.Clamp(frameTop.Value, 0f, viewport.y);
        float frameAreaHeight = viewport.y - frameAreaTop;
        float imageHeight = Mathf.Min(viewport.x / artAspect, frameAreaHeight / (1f - FrameTopFraction));
        float imageWidth = imageHeight * artAspect;
        float frameHeight = imageHeight * (1f - FrameTopFraction);
        float imageTop = frameAreaTop + (frameAreaHeight - frameHeight) / 2f - imageHeight * FrameTopFraction;
        return new Rect((viewport.x - imageWidth) / 2f, imageTop, imageWidth, imageHeight);
    }

    internal static Rect FeltBounds(Rect image) => Rect.MinMaxRect(
        image.x + 0.06f * image.width, image.y + 0.155f * image.height,
        image.x + 0.94f * image.width, image.y + 0.89f * image.height);
}
