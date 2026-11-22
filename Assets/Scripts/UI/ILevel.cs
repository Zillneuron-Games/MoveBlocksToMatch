
public interface ILevelSelector
{
    void Unlocked(int level, out bool unlocked, out bool nextToPLay, out int starsCount);
    void Select(int level);
}
