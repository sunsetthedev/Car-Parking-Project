namespace SmartPark.Models;

public static class PermissionCatalog
{
    public const string Type = "Permission";

    public const string DashboardView = "Dashboard.View";
    public const string ParkingEntry = "Parking.Entry";
    public const string ParkingExit = "Parking.Exit";
    public const string ParkingActiveView = "Parking.Active.View";
    public const string ParkingHistoryView = "Parking.History.View";
    public const string MembershipView = "Membership.View";
    public const string MembershipManage = "Membership.Manage";
    public const string PaymentView = "Payment.View";
    public const string PaymentCreate = "Payment.Create";
    public const string CustomerManage = "Customer.Manage";
    public const string VehicleManage = "Vehicle.Manage";
    public const string ParkingLayoutManage = "ParkingLayout.Manage";
    public const string UserManage = "User.Manage";
    public const string RoleManage = "Role.Manage";
    public const string SecurityLogView = "SecurityLog.View";
    public const string NotificationManage = "Notification.Manage";
    public const string EmailLogView = "EmailLog.View";

    public static IReadOnlyList<PermissionOption> All { get; } =
    [
        new(DashboardView, "Dashboard", "View dashboard"),
        new(ParkingEntry, "Parking", "Vehicle entry"),
        new(ParkingExit, "Parking", "Vehicle exit and cashier desk"),
        new(ParkingActiveView, "Parking", "View active parking sessions"),
        new(ParkingHistoryView, "Parking", "View parking history"),
        new(MembershipView, "Membership", "View memberships"),
        new(MembershipManage, "Membership", "Create, renew, and manage memberships"),
        new(PaymentView, "Payments", "View payments"),
        new(PaymentCreate, "Payments", "Record payments"),
        new(CustomerManage, "Management", "Manage customers"),
        new(VehicleManage, "Management", "Manage vehicles"),
        new(ParkingLayoutManage, "Management", "Manage floors, zones, spots, and rates"),
        new(UserManage, "Administration", "Manage users"),
        new(RoleManage, "Administration", "Create roles and assign permissions"),
        new(SecurityLogView, "Administration", "View security logs"),
        new(NotificationManage, "Administration", "Manage notifications"),
        new(EmailLogView, "Administration", "View email logs")
    ];

    public static IReadOnlyCollection<string> ForRole(string roleName) => roleName switch
    {
        "Admin" => All.Select(permission => permission.Name).ToArray(),
        "Staff" =>
        [
            DashboardView,
            ParkingEntry,
            ParkingActiveView,
            ParkingHistoryView,
            ParkingExit,
            PaymentView,
            PaymentCreate
        ],
        "Cashier" =>
        [
            DashboardView,
            MembershipView,
            MembershipManage,
            PaymentView,
            PaymentCreate,
            ParkingActiveView,
            ParkingExit
        ],
        "Customer" => [],
        _ => []
    };
}

public sealed record PermissionOption(string Name, string Group, string Description);
