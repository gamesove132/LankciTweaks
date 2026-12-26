namespace LankciTweaks.Taskbar;

public static class TaskbarLayout
{
    /// <summary>
    /// X position of the icon list inside its container so that the icons sit at the middle of the taskbar.
    /// All values are physical pixels. The result never pushes icons outside the container.
    /// </summary>
    public static int CenteredX(int taskbarLeft, int taskbarWidth, int containerLeft, int containerWidth, int iconsWidth)
    {
        var wanted = taskbarLeft + (taskbarWidth - iconsWidth) / 2 - containerLeft;
        return Math.Clamp(wanted, 0, Math.Max(0, containerWidth - iconsWidth));
    }
}

/// <summary>Applies or removes the experimental effects according to the current settings.</summary>
public interface ITaskbarEffectsHost { void Update(); }
