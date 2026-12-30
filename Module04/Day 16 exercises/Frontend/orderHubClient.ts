import * as signalR from "@microsoft/signalr";

export interface OrderStatusDto {
  orderId: number;
  status: string;
  updatedAtUtc: string;
}

export async function startOrderWatcher(
  baseUrl: string,
  orderId: number,
  getToken: () => string | Promise<string>,
  onStatusPush: (dto: OrderStatusDto) => void,
  refetchOrderOverHttp: (id: number) => Promise<void>
): Promise<signalR.HubConnection> {
  const connection = new signalR.HubConnectionBuilder()
    .withUrl(`${baseUrl}/hubs/orders`, {
      accessTokenFactory: () => getToken(),
    })
    .withAutomaticReconnect()
    .build();

  connection.on("OrderStatusChanged", (dto: OrderStatusDto) => {
    onStatusPush(dto);
  });

  // Re-join the order group after automatic reconnect and refetch current HTTP state
  // to avoid missing transitions that happened while offline.
  connection.onreconnected(async () => {
    await connection.invoke("Watch", orderId);
    await refetchOrderOverHttp(orderId);
  });

  await connection.start();
  await connection.invoke("Watch", orderId);
  await refetchOrderOverHttp(orderId);

  return connection;
}
