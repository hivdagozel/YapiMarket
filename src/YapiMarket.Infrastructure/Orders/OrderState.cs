using MassTransit;

namespace YapiMarket.Infrastructure.Orders;

public class OrderState : SagaStateMachineInstance
{
    public Guid CorrelationId { get; set; }
    public string CurrentState { get; set; } = "";
    public byte[] RowVersion { get; set; } = [];
}

public class OrderStateMachine : MassTransitStateMachine<OrderState>
{
    public State Reserving { get; private set; } = null!;
    public State Paying { get; private set; } = null!;
    public State Compensating { get; private set; } = null!;
    public State Completing { get; private set; } = null!;
    public State Approved { get; private set; } = null!;
    public State Failed { get; private set; } = null!;
    public Event<Application.Orders.OrderCreated> Created { get; private set; } = null!;
    public Event<Application.Orders.StockReserved> Reserved { get; private set; } = null!;
    public Event<Application.Orders.StockRejected> Rejected { get; private set; } = null!;
    public Event<Application.Orders.PaymentApproved> Paid { get; private set; } = null!;
    public Event<Application.Orders.PaymentDeclined> Declined { get; private set; } = null!;
    public Event<Application.Orders.StockReleased> Released { get; private set; } = null!;
    public Event<Application.Orders.OrderCompleted> Completed { get; private set; } = null!;

    public OrderStateMachine()
    {
        InstanceState(x => x.CurrentState);
        Event(() => Created, x => x.CorrelateById(c => c.Message.CorrelationId));
        Event(() => Reserved, x => x.CorrelateById(c => c.Message.CorrelationId));
        Event(() => Rejected, x => x.CorrelateById(c => c.Message.CorrelationId));
        Event(() => Paid, x => x.CorrelateById(c => c.Message.CorrelationId));
        Event(() => Declined, x => x.CorrelateById(c => c.Message.CorrelationId));
        Event(() => Released, x => x.CorrelateById(c => c.Message.CorrelationId));
        Event(() => Completed, x => x.CorrelateById(c => c.Message.CorrelationId));

        Initially(When(Created).Publish(c => new Application.Orders.ReserveStock(c.Saga.CorrelationId)).TransitionTo(Reserving));
        During(Reserving,
            When(Reserved).Publish(c => new Application.Orders.ProcessPayment(c.Saga.CorrelationId)).TransitionTo(Paying),
            When(Rejected).Publish(c => new Application.Orders.CompleteOrder(c.Saga.CorrelationId, false, c.Message.Reason)).TransitionTo(Completing));
        During(Paying,
            When(Paid).Publish(c => new Application.Orders.CompleteOrder(c.Saga.CorrelationId, true, null)).TransitionTo(Completing),
            When(Declined).Publish(c => new Application.Orders.ReleaseStock(c.Saga.CorrelationId, c.Message.Reason)).TransitionTo(Compensating));
        During(Compensating, When(Released).Publish(c => new Application.Orders.CompleteOrder(c.Saga.CorrelationId, false, c.Message.Reason)).TransitionTo(Completing));
        During(Completing, When(Completed).IfElse(c => c.Message.Succeeded,
            yes => yes.TransitionTo(Approved), no => no.TransitionTo(Failed)));
        DuringAny(Ignore(Created), Ignore(Reserved), Ignore(Rejected), Ignore(Paid), Ignore(Declined), Ignore(Released), Ignore(Completed));
    }
}
