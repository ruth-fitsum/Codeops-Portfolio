import * as signalR from "@microsoft/signalr";

export interface OrderStatusChangeDto {
  orderId: number;
  previousStatus: string;
  currentStatus: string;
  changedAtUtc: string;
}

export class OrderLiveWatcher {
  private readonly watchedOrders = new Set<number>();
  private connection?: signalR.HubConnection;

  public async connect(
    baseUrl: string,
    getAccessToken: () => string | Promise<string>,
    onStatusChange: (change: OrderStatusChangeDto) => void,
    refetchOrderHttp: (orderId: number) => Promise<void>
  ): Promise<signalR.HubConnection> {
    const conn = new signalR.HubConnectionBuilder()
      .withUrl(`${baseUrl}/hubs/orders`, {
        accessTokenFactory: () => getAccessToken(),
      })
      .withAutomaticReconnect()
      .build();

    conn.on("OrderStatusChanged", (payload: OrderStatusChangeDto) => {
      onStatusChange(payload);
    });

    // Re-join all tracked order groups after reconnect and refetch authoritative order state over HTTP.
    conn.onreconnected(async () => {
      for (const orderId of this.watchedOrders) {
        await conn.invoke("Watch", orderId);
        await refetchOrderHttp(orderId);
      }
    });

    await conn.start();
    this.connection = conn;
    return conn;
  }

  public async watchOrder(
    orderId: number,
    refetchOrderHttp: (id: number) => Promise<void>
  ): Promise<void> {
    if (!this.connection) {
      throw new Error("Hub connection is not started.");
    }

    await this.connection.invoke("Watch", orderId);
    this.watchedOrders.add(orderId);
    await refetchOrderHttp(orderId);
  }
}
