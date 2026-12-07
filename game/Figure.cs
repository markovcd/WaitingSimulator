using System.Numerics;
using WaitingSim;

namespace WaitingSimulator.Game;

/// <summary>
/// The low-poly humanoid every agent and the clerk is drawn as: its parts and where they hang, the colors it comes in, how
/// each agent's look is picked from its id so a replay looks the same, and how far its limbs swing while it walks.
/// Facing -z, with its face on the front of its head, it fits front to back inside the sim's body.
/// </summary>
internal static class Figure
{
    /// <summary>How tall a figure stands at its usual size, in meters.</summary>
    public const float Height = 1.733f;

    /// <summary>How high a figure's eyes are, and the player's camera with them.</summary>
    public const float EyeHeight = 1.6f;

    /// <summary>The furthest a limb swings from hanging straight, in radians.</summary>
    public const float MaxSwing = 0.35f;

    private const float HipHeight = 0.86f;
    private const float HipHalfWidth = 0.085f;
    private const float ShoulderHeight = 1.325f;
    private const float ShoulderHalfWidth = 0.2f;
    private const float NeckHeight = 1.44f;

    /// <summary>How far below the shoulder the elbow is.</summary>
    private const float UpperArm = 0.26f;

    /// <summary>Ticks for one stride: a swing forward and back.</summary>
    private const float StrideTicks = 0.7f * TickRate.PerSecond;

    private static readonly float[] Heights = [0.95f, 0.975f, 1f, 1.025f, 1.05f];

    private static readonly float[] Builds = [1f, 0.92f, 1.08f, 0.96f, 1.14f, 1f, 1.04f];

    private static readonly Paint[] SkinColors = [new(0.78f, 0.62f, 0.52f), new(0.7f, 0.52f, 0.39f), new(0.54f, 0.37f, 0.26f), new(0.38f, 0.26f, 0.19f)];

    private static readonly Paint[] ShirtColors =
    [
        new(0.2f, 0.45f, 0.47f), new(0.72f, 0.54f, 0.2f), new(0.68f, 0.33f, 0.29f), new(0.45f, 0.4f, 0.62f),
        new(0.42f, 0.54f, 0.36f), new(0.72f, 0.69f, 0.6f), new(0.27f, 0.38f, 0.6f), new(0.64f, 0.43f, 0.49f),
    ];

    private static readonly Paint[] HairColors =
    [
        new(0.13f, 0.1f, 0.09f), new(0.27f, 0.17f, 0.11f), new(0.7f, 0.56f, 0.3f), new(0.52f, 0.23f, 0.12f), new(0.4f, 0.27f, 0.16f), new(0.6f, 0.59f, 0.57f),
    ];

    private static readonly Paint[] GearColors = [new(0.62f, 0.2f, 0.17f), new(0.16f, 0.21f, 0.33f), new(0.2f, 0.36f, 0.25f), new(0.74f, 0.44f, 0.15f)];

    private static readonly Paint[] TrouserColors = [new(0.16f, 0.2f, 0.32f), new(0.21f, 0.22f, 0.25f), new(0.55f, 0.48f, 0.36f), new(0.32f, 0.24f, 0.19f), new(0.27f, 0.36f, 0.5f)];

    /// <summary>A ball's cross-sections, bottom to top: how high each is and how wide, as shares of the ball's half size.</summary>
    private static readonly (float Height, float Width)[] BallRings = [(-1f, 0.3f), (-0.8f, 0.68f), (-0.45f, 0.93f), (0f, 1f), (0.45f, 0.93f), (0.8f, 0.68f), (1f, 0.3f)];

    public const string LeftEye = "LeftEye";
    public const string RightEye = "RightEye";
    public const string LeftBrow = "LeftBrow";
    public const string RightBrow = "RightBrow";
    public const string LeftMouth = "LeftMouth";
    public const string RightMouth = "RightMouth";

    /// <summary>The middle of the head, which its hair, beard and cap are shaped round.</summary>
    private static readonly Vector3 HeadCenter = new(0f, 1.565f, 0f);

    /// <summary>How tall each half of a shut mouth is, in meters.</summary>
    public const float MouthHeight = 0.008f;

    /// <summary>The color of every figure's shoes.</summary>
    public static Paint Shoes { get; } = new(0.17f, 0.15f, 0.15f);

    /// <summary>The color of every shoe's sole.</summary>
    public static Paint Sole { get; } = new(0.75f, 0.74f, 0.72f);

    /// <summary>The color of every figure's eyes, brows and mouth.</summary>
    public static Paint Features { get; } = new(0.13f, 0.1f, 0.1f);

    /// <summary>The clerk's look: usual size, gray-haired, in a long-sleeved blue shirt and glasses.</summary>
    public static Look Clerk { get; } = new(1f, 1.08f, SkinColors[0], new(0.27f, 0.34f, 0.44f), TrouserColors[1], HairColors[^1], GearColors[1], Wear.LongSleeves | Wear.Glasses);

    public static IReadOnlyList<FigurePart> Parts { get; } =
    [
        Loft("Hips", Vector3.Zero, Limb.Body, Swatch.Trousers, [new(0.8f, 0.09f, 0.075f), new(0.84f, 0.135f, 0.095f), new(0.92f, 0.15f, 0.1f), new(0.99f, 0.145f, 0.098f)]),

        // Its bottom ring is the shirt's hem, hanging outside the trousers; its top closes round the neck.
        Loft("Torso", Vector3.Zero, Limb.Body, Swatch.Shirt,
        [
            new(0.95f, 0.158f, 0.108f), new(1f, 0.152f, 0.102f), new(1.12f, 0.155f, 0.105f), new(1.24f, 0.178f, 0.115f),
            new(1.31f, 0.2f, 0.108f), new(1.35f, 0.185f, 0.095f), new(1.385f, 0.09f, 0.07f), new(1.405f, 0.05f, 0.05f),
        ]),
        Loft("Neck", Vector3.Zero, Limb.Body, Swatch.Skin, [new(1.37f, 0.047f, 0.05f, 0.005f), new(1.46f, 0.044f, 0.047f, 0.005f)]),

        // The head and what covers it are shells round one center: hair, a beard and a cap sit outside the head except
        // at the face, where they pass behind it and leave a hairline. Head parts are placed in figure space and hang
        // from the neck, which the head turns on.
        Loft("Head", OnHead(HeadCenter), Limb.Head, Swatch.Skin,
        [
            new(-0.146f, 0.034f, 0.039f, -0.022f), new(-0.118f, 0.069f, 0.078f, -0.013f), new(-0.067f, 0.096f, 0.103f, -0.004f), new(0f, 0.109f, 0.116f),
            new(0.056f, 0.108f, 0.116f), new(0.1f, 0.09f, 0.1f, 0.002f), new(0.129f, 0.056f, 0.065f, 0.004f), new(0.14f, 0.022f, 0.027f, 0.004f),
        ]),
        Ball("LeftEar", OnHead(new(-0.109f, 1.56f, 0.01f)), new(0.016f, 0.031f, 0.02f), Limb.Head, Swatch.Skin),
        Ball("RightEar", OnHead(new(0.109f, 1.56f, 0.01f)), new(0.016f, 0.031f, 0.02f), Limb.Head, Swatch.Skin),
        Loft("Hair", OnHead(HeadCenter), Limb.Head, Swatch.Hair,
        [
            new(-0.1f, 0.085f, 0.055f, 0.055f), new(-0.04f, 0.112f, 0.095f, 0.031f), new(0.022f, 0.117f, 0.11f, 0.018f), new(0.08f, 0.115f, 0.119f, 0.004f),
            new(0.115f, 0.1f, 0.108f, 0.004f), new(0.14f, 0.074f, 0.083f, 0.006f), new(0.158f, 0.034f, 0.04f, 0.008f),
        ]),
        Loft("LongHair", OnHead(HeadCenter), Limb.Head, Swatch.Hair, [new(-0.2f, 0.118f, 0.05f, 0.082f), new(-0.11f, 0.116f, 0.052f, 0.076f), new(-0.02f, 0.113f, 0.054f, 0.07f)], Wear.LongHair),
        Loft("Bob", OnHead(HeadCenter), Limb.Head, Swatch.Hair, [new(-0.13f, 0.125f, 0.098f, 0.04f), new(-0.08f, 0.122f, 0.097f, 0.036f), new(-0.03f, 0.117f, 0.094f, 0.033f)], Wear.Bob),
        Ball("Bun", OnHead(new(0f, 1.685f, 0.115f)), new(0.042f, 0.042f, 0.042f), Limb.Head, Swatch.Hair, Wear.Bun),
        Loft("Beard", OnHead(HeadCenter), Limb.Head, Swatch.Hair, [new(-0.156f, 0.038f, 0.044f, -0.024f), new(-0.124f, 0.073f, 0.082f, -0.015f), new(-0.09f, 0.09f, 0.097f, -0.007f), new(-0.03f, 0.113f, 0.09f, 0.03f)], Wear.Beard),
        Loft("Cap", OnHead(HeadCenter), Limb.Head, Swatch.Gear,
            [new(0.068f, 0.121f, 0.126f, 0.006f), new(0.1f, 0.117f, 0.123f, 0.004f), new(0.14f, 0.09f, 0.097f, 0.006f), new(0.168f, 0.045f, 0.05f, 0.008f)], Wear.Cap),
        new("Brim", PartShape.Box, new(0.16f, 0.012f, 0.085f), OnHead(new(0f, 1.639f, -0.135f)), Limb.Head, Swatch.Gear, Wear: Wear.Cap),
        Loft("Hood", Vector3.Zero, Limb.Body, Swatch.Shirt, [new(1.33f, 0.09f, 0.03f, 0.1f), new(1.39f, 0.125f, 0.045f, 0.095f), new(1.44f, 0.1f, 0.04f, 0.085f)], Wear.Hood),
        Loft("Backpack", Vector3.Zero, Limb.Body, Swatch.Gear,
            [new(1f, 0.1f, 0.035f, 0.14f), new(1.06f, 0.13f, 0.04f, 0.14f), new(1.28f, 0.13f, 0.04f, 0.14f), new(1.35f, 0.1f, 0.035f, 0.135f)], Wear.Backpack),
        Loft("BagBelt", Vector3.Zero, Limb.Body, Swatch.Gear, [new(0.955f, 0.162f, 0.112f), new(0.99f, 0.158f, 0.108f)], Wear.Bag),
        Ball("Bag", new(0f, 0.97f, -0.125f), new(0.075f, 0.04f, 0.035f), Limb.Body, Swatch.Gear, Wear.Bag),
        Ball("Nose", OnHead(new(0f, 1.545f, -0.117f)), new(0.014f, 0.02f, 0.014f), Limb.Head, Swatch.Skin),
        Ball(LeftEye, OnHead(new(-0.04f, 1.572f, -0.108f)), new(0.017f, 0.023f, 0.009f), Limb.Head, Swatch.Features),
        Ball(RightEye, OnHead(new(0.04f, 1.572f, -0.108f)), new(0.017f, 0.023f, 0.009f), Limb.Head, Swatch.Features),
        new(LeftBrow, PartShape.Box, new(0.045f, 0.01f, 0.012f), OnHead(new(-0.041f, 1.615f, -0.11f)), Limb.Head, Swatch.Features),
        new(RightBrow, PartShape.Box, new(0.045f, 0.01f, 0.012f), OnHead(new(0.041f, 1.615f, -0.11f)), Limb.Head, Swatch.Features),
        new(LeftMouth, PartShape.Box, new(0.03f, MouthHeight, 0.012f), OnHead(new(-0.015f, 1.5f, -0.105f)), Limb.Head, Swatch.Features),
        new(RightMouth, PartShape.Box, new(0.03f, MouthHeight, 0.012f), OnHead(new(0.015f, 1.5f, -0.105f)), Limb.Head, Swatch.Features),
        .. Glasses(),
        .. Arm(Limb.LeftArm),
        .. Arm(Limb.RightArm),
        .. Leg(Limb.LeftLeg),
        .. Leg(Limb.RightLeg),
    ];

    /// <summary>How far each arm hangs out from straight down, in radians, so arms clear the body.</summary>
    public const float ArmSplay = 0.07f;

    /// <summary>Where <paramref name="limb"/> swings from, from the feet of the figure standing straight.</summary>
    public static Vector3 Pivot(Limb limb) => limb switch
    {
        Limb.LeftArm => new(-ShoulderHalfWidth, ShoulderHeight, 0f),
        Limb.RightArm => new(ShoulderHalfWidth, ShoulderHeight, 0f),
        Limb.LeftForearm => new(-ShoulderHalfWidth, ShoulderHeight - UpperArm, 0f),
        Limb.RightForearm => new(ShoulderHalfWidth, ShoulderHeight - UpperArm, 0f),
        Limb.LeftLeg => new(-HipHalfWidth, HipHeight, 0f),
        Limb.RightLeg => new(HipHalfWidth, HipHeight, 0f),
        Limb.Head => new(0f, NeckHeight, 0f),
        _ => Vector3.Zero,
    };

    /// <summary>What <paramref name="limb"/> hangs from: a forearm from its arm, everything else from the body.</summary>
    public static Limb Parent(Limb limb) => limb switch
    {
        Limb.LeftForearm => Limb.LeftArm,
        Limb.RightForearm => Limb.RightArm,
        _ => Limb.Body,
    };

    /// <summary>The look of agent <paramref name="agent"/>, the same every time, and different from its neighbors'.</summary>
    public static Look For(AgentId agent)
    {
        var id = agent.Value;
        return new(
            Heights[(id * 3) % Heights.Length],
            Builds[id % Builds.Length],
            SkinColors[(id * 3) % SkinColors.Length],
            ShirtColors[(id * 3) % ShirtColors.Length],
            TrouserColors[(id * 2) % TrouserColors.Length],
            HairColors[(id * 5) % HairColors.Length],
            GearColors[(id / 2) % GearColors.Length],
            (id % 3 == 0 ? Wear.Hood : Wear.None) | (id % 5 == 2 ? Wear.Cap : Wear.None) | (id % 4 == 1 ? Wear.Backpack : Wear.None)
                | (id % 4 == 3 ? Wear.Glasses : Wear.None) | (id % 6 == 4 ? Wear.Beard : Wear.None)
                | (id % 7 is 1 or 5 && id % 6 != 4 && id % 5 != 2 ? Wear.LongHair : Wear.None) | (id % 5 == 3 && id % 4 != 1 ? Wear.Bag : Wear.None)
                | (id % 7 == 3 && id % 6 != 4 && id % 5 != 2 ? Wear.Bun : Wear.None) | (id % 7 == 6 && id % 6 != 4 ? Wear.Bob : Wear.None) | (id % 3 != 1 ? Wear.LongSleeves : Wear.None));
    }

    /// <summary>
    /// How far the legs swing forward at <paramref name="tick"/> walking at <paramref name="speed"/>; the arms swing the other
    /// way. A stride at walking speed or faster swings <see cref="MaxSwing"/>; standing still swings nothing.
    /// </summary>
    public static float Swing(float speed, float walkSpeed, float tick) =>
        MaxSwing * Math.Clamp(speed / walkSpeed, 0f, 1f) * MathF.Sin(MathF.Tau * tick / StrideTicks);

    /// <summary>A lofted part through <paramref name="rings"/>, sized by the box round them.</summary>
    private static FigurePart Loft(string name, Vector3 center, Limb limb, Swatch swatch, Ring[] rings, Wear wear = Wear.None)
    {
        var width = rings.Max(ring => ring.HalfWidth) * 2f;
        var depth = rings.Max(ring => ring.HalfDepth + MathF.Abs(ring.Back)) * 2f;
        return new(name, PartShape.Loft, new(width, rings[^1].Height - rings[0].Height, depth), center, limb, swatch, Wear: wear, Rings: rings);
    }

    /// <summary>A rounded lump at <paramref name="center"/> reaching <paramref name="half"/> each way: a loft through a ball's cross-sections.</summary>
    private static FigurePart Ball(string name, Vector3 center, Vector3 half, Limb limb, Swatch swatch, Wear wear = Wear.None) =>
        Loft(name, center, limb, swatch, [.. BallRings.Select(ring => new Ring(ring.Height * half.Y, ring.Width * half.X, ring.Width * half.Z))], wear);

    /// <summary>A head part placed at <paramref name="figure"/>, from the feet, hung from the neck.</summary>
    private static Vector3 OnHead(Vector3 figure) => figure - Pivot(Limb.Head);

    /// <summary>Glasses: a frame round each eye, joined across the nose, with arms back to the ears.</summary>
    private static FigurePart[] Glasses()
    {
        FigurePart Bar(string name, Vector3 size, Vector3 center) => new(name, PartShape.Box, size, OnHead(center), Limb.Head, Swatch.Features, Wear: Wear.Glasses);
        return
        [
            Bar("Frames", new(0.14f, 0.007f, 0.008f), new(0f, 1.6f, -0.121f)),
            Bar("LeftRim", new(0.057f, 0.007f, 0.008f), new(-0.041f, 1.544f, -0.119f)),
            Bar("RightRim", new(0.057f, 0.007f, 0.008f), new(0.041f, 1.544f, -0.119f)),
            Bar("LeftInnerRim", new(0.007f, 0.056f, 0.008f), new(-0.016f, 1.572f, -0.121f)),
            Bar("RightInnerRim", new(0.007f, 0.056f, 0.008f), new(0.016f, 1.572f, -0.121f)),
            Bar("LeftOuterRim", new(0.007f, 0.056f, 0.008f), new(-0.066f, 1.572f, -0.117f)),
            Bar("RightOuterRim", new(0.007f, 0.056f, 0.008f), new(0.066f, 1.572f, -0.117f)),
            Bar("LeftTemple", new(0.006f, 0.007f, 0.1f), new(-0.11f, 1.6f, -0.06f)),
            Bar("RightTemple", new(0.006f, 0.007f, 0.1f), new(0.11f, 1.6f, -0.06f)),
        ];
    }

    /// <summary>An arm from its shoulder: a short sleeve rounded over the shoulder, a bare forearm, a long sleeve over it for those who wear one, and a hand.</summary>
    private static FigurePart[] Arm(Limb limb)
    {
        var forearm = limb == Limb.LeftArm ? Limb.LeftForearm : Limb.RightForearm;
        return
        [
            Loft($"{limb}Sleeve", Vector3.Zero, limb, Swatch.Shirt,
                [new(-0.27f, 0.04f, 0.042f), new(-0.14f, 0.044f, 0.046f), new(-0.04f, 0.047f, 0.049f), new(0.005f, 0.042f, 0.044f), new(0.02f, 0.03f, 0.032f)]),
            Loft($"{forearm}Skin", Vector3.Zero, forearm, Swatch.Skin, [new(-0.25f, 0.03f, 0.032f), new(-0.12f, 0.036f, 0.038f), new(0f, 0.038f, 0.04f), new(0.02f, 0.03f, 0.032f)]),
            Loft($"{forearm}Sleeve", Vector3.Zero, forearm, Swatch.Shirt,
                [new(-0.235f, 0.036f, 0.038f), new(-0.12f, 0.039f, 0.041f), new(-0.01f, 0.039f, 0.041f), new(0.02f, 0.032f, 0.034f)], Wear.LongSleeves),
            Ball($"{limb}Hand", new(0f, -0.295f, 0f), new(0.03f, 0.05f, 0.038f), forearm, Swatch.Skin),
        ];
    }

    /// <summary>A leg from its hip: a trouser leg with a cuff, and a shoe on its sole, toe forward.</summary>
    private static FigurePart[] Leg(Limb limb) =>
    [
        Loft($"{limb}Trouser", Vector3.Zero, limb, Swatch.Trousers,
            [new(-0.8f, 0.058f, 0.068f), new(-0.76f, 0.052f, 0.06f), new(-0.42f, 0.06f, 0.066f), new(-0.05f, 0.08f, 0.086f), new(0.06f, 0.078f, 0.084f)]),
        Loft($"{limb}Shoe", Vector3.Zero, limb, Swatch.Shoes, [new(-0.84f, 0.052f, 0.12f, -0.03f), new(-0.8f, 0.048f, 0.105f, -0.022f), new(-0.765f, 0.042f, 0.07f)]),
        Loft($"{limb}Sole", Vector3.Zero, limb, Swatch.Sole, [new(-0.86f, 0.056f, 0.126f, -0.03f), new(-0.835f, 0.056f, 0.126f, -0.03f)]),
    ];
}
