# Day 16 Mini Project — Live Order Status Hub

## Public Surfaces: Route Table & SignalR Hub

### HTTP Route Table
| Method | Route | Auth / Policy | Purpose |
| :--- | :--- | :--- | :--- |
| `GET` | `/api/orders/{orderId}` | Authenticated + Order Owner/Actor | Fetch authoritative order state (also used on hub reconnect) |
| `PUT` | `/api/menus/{menuItemId}/photo` | Authenticated + Menu Owner/Manager | Upload or replace public menu photograph |
| `GET` | `/api/menus/{menuItemId}/photo` | Public / Read Policy | Read public menu photograph (`Cache-Control: public, max-age=86400`) |
| `PUT` | `/api/deliveries/{deliveryId}/confirmation` | Authenticated + Delivery Actor/Owner | Upload or replace private delivery confirmation |
| `GET` | `/api/deliveries/{deliveryId}/confirmation` | Authenticated + Resource Auth | Read private delivery confirmation (`Cache-Control: private, no-store`) |

### SignalR Hub Surface
| Hub Endpoint | Auth | Token Extraction | Group / Join Rule | Client Push Event & Payload |
| :--- | :--- | :--- | :--- | :--- |
| `/hubs/orders` (`OrderHub`) | `[Authorize]` + `.RequireAuthorization()` | `access_token` query string scoped strictly to `/hubs` | `Watch(orderId)` checks order ownership/access via `IOrderReadService` resource check and throws `HubException` if unauthorized | `OrderStatusChanged` pushing `OrderStatusChangeDto(OrderId, PreviousStatus, CurrentStatus, ChangedAtUtc)` (no entity, token, or PII) |

## Reliability & State Notes
- Clients re-join active order groups in `onreconnected` and refetch `/api/orders/{orderId}` over HTTP so no critical state change relies solely on a live socket push.
