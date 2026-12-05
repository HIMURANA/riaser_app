namespace ProBix.Entity.Auth
{
    /// Row-level visibility of a permission (stored per role + menu in menu_permission.data_scope).
    public enum EDataScope
    {
        /// Only records the caller owns (what "owns" means is defined by each feature, e.g. assigned leads, collected properties).
        Own = 1,
        /// Records owned by anyone holding a role in the caller's branch.
        Branch = 2,
        /// Everything.
        All = 3
    }
}
