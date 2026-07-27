namespace Amag.Symmetry.Api.DemoMode;

/// <summary>
/// Thrown by the demo-mode "blocked" mutation client implementations - a structural backstop
/// beyond DemoModeBlockFilter, in case a future mutating endpoint is added and someone forgets
/// to attach the filter. Should never actually surface in practice (the filter catches every
/// current mutating request first), but SymmetryExceptionHandler still maps it to a clean 403
/// rather than letting it fall through as a raw 500.
/// </summary>
public sealed class DemoModeMutationBlockedException : Exception
{
    public DemoModeMutationBlockedException()
        : base("Demo mode is enabled - mutating actions are disabled and AMAG is never called.")
    {
    }
}
