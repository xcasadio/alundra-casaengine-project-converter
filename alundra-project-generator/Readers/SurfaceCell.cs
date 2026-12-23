namespace AlundraCasaEngineProjectConverter.Readers;

public enum SlopeProfile
{
    Flat = 0,
    AlongY = 1,
    AlongXReversed = 2,
    AlongX = 3,
}

[Flags]
public enum PassageRestrictions
{
    None = 0,
    ClassB = 0x0001,
    Base = 0x0040,
    ClassA = 0x1000,
}

/// <summary>A lossless authoring view of the four raw terrain bytes.</summary>
public readonly record struct SurfaceCell
{
    private const int SlopeMask = 0x03;
    private const int SurfaceMask = 0x0e;
    private const int RestrictionMask = 0x1041;

    public byte Height { get; }
    public byte RawSlope { get; }
    public byte RawSurface { get; }
    public byte RawWalkability { get; }
    public SlopeProfile Profile => (SlopeProfile)(RawSlope & SlopeMask);
    public int SurfaceType => (RawSurface & SurfaceMask) >> 1;
    public PassageRestrictions Restrictions =>
        (PassageRestrictions)((RawWalkability | (RawSurface << 8)) & RestrictionMask);

    public SurfaceCell(int height, int slope, int surface, int walkability)
    {
        Height = RequireByte(height, nameof(height));
        RawSlope = RequireByte(slope, nameof(slope));
        RawSurface = RequireByte(surface, nameof(surface));
        RawWalkability = RequireByte(walkability, nameof(walkability));
    }

    public SurfaceCell WithHeight(int height) => new(height, RawSlope, RawSurface, RawWalkability);

    public SurfaceCell WithProfile(SlopeProfile profile)
    {
        if ((uint)profile > SlopeMask)
            throw new ArgumentOutOfRangeException(nameof(profile), profile, "Slope profile must be in the range 0..3.");
        return new(Height, (RawSlope & ~SlopeMask) | (int)profile, RawSurface, RawWalkability);
    }

    public SurfaceCell WithSurfaceType(int surfaceType)
    {
        if ((uint)surfaceType > 7)
            throw new ArgumentOutOfRangeException(nameof(surfaceType), surfaceType, "Surface type must be in the range 0..7.");
        return new(Height, RawSlope, (RawSurface & ~SurfaceMask) | (surfaceType << 1), RawWalkability);
    }

    public SurfaceCell WithRestrictions(PassageRestrictions restrictions)
    {
        if (((int)restrictions & ~RestrictionMask) != 0)
            throw new ArgumentOutOfRangeException(nameof(restrictions), restrictions, "Only Base, ClassA and ClassB restriction bits are supported.");
        var bits = (int)restrictions;
        return new(Height, RawSlope, (RawSurface & ~(RestrictionMask >> 8)) | (bits >> 8),
            (RawWalkability & ~(RestrictionMask & 0xff)) | (bits & 0xff));
    }

    private static byte RequireByte(int value, string name)
    {
        if ((uint)value > byte.MaxValue)
            throw new ArgumentOutOfRangeException(name, value, "Terrain field must be in the range 0..255.");
        return (byte)value;
    }
}
