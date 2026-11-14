using System;

public interface ILevelSelector
{
    bool Unlocked(int level, out int starsCount);
    void Select(int level);
}
