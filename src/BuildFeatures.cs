namespace SuiGuang
{
    // Release policy lives here, not in player preferences or external JSON.
    // build.ps1 -PublicRelease disables every custom-food entry point.
    internal static class BuildFeatures
    {
        internal static bool CustomFoodsEnabled
        {
            get
            {
#if PUBLIC_RELEASE
                return false;
#else
                return true;
#endif
            }
        }
    }
}
