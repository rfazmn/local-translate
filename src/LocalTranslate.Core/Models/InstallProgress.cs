namespace LocalTranslate.Core.Models;

public readonly record struct InstallProgress(InstallStage Stage, long BytesDone, long BytesTotal, double BytesPerSecond)
{
    public double Fraction => BytesTotal == 0 ? 0 : (double)BytesDone / BytesTotal;
}
