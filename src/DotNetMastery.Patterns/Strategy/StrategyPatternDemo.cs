namespace DotNetMastery.Patterns.Strategy;

/// <summary>
/// Demonstrates the Strategy Pattern.
/// Defines a family of interchangeable algorithms, encapsulating each one,
/// and allowing them to be swapped dynamically at runtime without altering the host class.
/// </summary>
public static class StrategyPatternDemo
{
    /// <summary>
    /// Contract defining an interchangeable payment processing algorithm.
    /// </summary>
    public interface IPaymentStrategy
    {
        /// <summary>Gets the human-readable name of the payment method.</summary>
        string PaymentMethodName { get; }

        /// <summary>
        /// Processes a payment for the given monetary amount.
        /// </summary>
        /// <param name="amount">Amount to charge.</param>
        string Pay(decimal amount);
    }

    /// <summary>
    /// Payment strategy handling credit card transactions.
    /// </summary>
    public class CreditCardPaymentStrategy : IPaymentStrategy
    {
        /// <inheritdoc />
        public string PaymentMethodName => "CreditCard";

        /// <inheritdoc />
        public string Pay(decimal amount) =>
            $"Paid ${amount:F2} via Credit Card.";
    }

    /// <summary>
    /// Payment strategy handling PayPal checkout transactions.
    /// </summary>
    public class PayPalPaymentStrategy : IPaymentStrategy
    {
        /// <inheritdoc />
        public string PaymentMethodName => "PayPal";

        /// <inheritdoc />
        public string Pay(decimal amount) =>
            $"Paid ${amount:F2} via PayPal.";
    }

    /// <summary>
    /// Payment strategy handling cryptocurrency settlements via Bitcoin.
    /// </summary>
    public class BitcoinPaymentStrategy : IPaymentStrategy
    {
        /// <inheritdoc />
        public string PaymentMethodName => "Bitcoin";

        /// <inheritdoc />
        public string Pay(decimal amount) =>
            $"Paid {amount:F4} BTC via Blockchain.";
    }

    /// <summary>
    /// Context class delegating payment execution to a dynamically replaceable <see cref="IPaymentStrategy"/>.
    /// </summary>
    public class PaymentProcessor
    {
        private IPaymentStrategy _strategy;

        /// <summary>
        /// Initializes a new instance of <see cref="PaymentProcessor"/> with an initial strategy.
        /// </summary>
        /// <param name="initialStrategy">Initial payment strategy to use.</param>
        public PaymentProcessor(IPaymentStrategy initialStrategy)
        {
            _strategy = initialStrategy ?? throw new ArgumentNullException(nameof(initialStrategy));
        }

        /// <summary>
        /// Replaces the active payment strategy at runtime.
        /// </summary>
        /// <param name="strategy">New payment strategy implementation.</param>
        public void SetStrategy(IPaymentStrategy strategy)
        {
            _strategy = strategy ?? throw new ArgumentNullException(nameof(strategy));
        }

        /// <summary>Gets the name of the currently active payment strategy.</summary>
        public string CurrentStrategyName => _strategy.PaymentMethodName;

        /// <summary>
        /// Executes the payment using the active strategy.
        /// </summary>
        /// <param name="amount">Amount to process.</param>
        public string Process(decimal amount)
        {
            return _strategy.Pay(amount);
        }
    }
}
