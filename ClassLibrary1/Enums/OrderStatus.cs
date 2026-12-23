using eCommerce.Utilities.Exceptions;

namespace eCommerce.Utilities.Enums
{
    public enum OrderStatus
    {
        Pending,
        Confirmed,
        Shipped,
        Delivered,
        Cancelled
    }

    public static class OrderStatusHelper
    {
        private static readonly Dictionary<OrderStatus, HashSet<OrderStatus>> AllowedTransitions = new()
        {
            [OrderStatus.Pending] = [OrderStatus.Confirmed, OrderStatus.Shipped, OrderStatus.Cancelled],
            [OrderStatus.Confirmed] = [OrderStatus.Shipped, OrderStatus.Cancelled],
            [OrderStatus.Shipped] = [OrderStatus.Delivered],
            [OrderStatus.Delivered] = [],
            [OrderStatus.Cancelled] = []
        };

        public static OrderStatus Parse(string status)
        {
            if (!string.IsNullOrWhiteSpace(status) &&
                Enum.TryParse<OrderStatus>(status.Trim(), ignoreCase: true, out var parsed) &&
                Enum.IsDefined(typeof(OrderStatus), parsed))
            {
                return parsed;
            }

            throw new BadRequestException(
                $"Invalid order status '{status}'. Allowed values: {string.Join(", ", Enum.GetNames<OrderStatus>())}.");
        }

        public static bool CanTransition(OrderStatus current, OrderStatus next)
        {
            if (current == next)
            {
                return true;
            }

            return AllowedTransitions.TryGetValue(current, out var allowed) && allowed.Contains(next);
        }
    }
}
