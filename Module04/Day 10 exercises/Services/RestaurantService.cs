using AddisEats.Api.DTOs;
using AddisEats.Api.Models;
namespace AddisEats.Api.Services;
public class RestaurantService : IRestaurantService {
 private readonly ILogger<RestaurantService> _logger;
 private readonly IHttpContextAccessor _httpContextAccessor;
 private string CorrelationId => _httpContextAccessor.HttpContext?.TraceIdentifier ?? "background";
 private readonly List<Restaurant> _restaurants = BuildSeed();
 public RestaurantService(ILogger<RestaurantService> logger, IHttpContextAccessor httpContextAccessor) { _logger = logger; _httpContextAccessor = httpContextAccessor; }
 private static List<Restaurant> BuildSeed() {
  string[] names = ["Bole Sunrise Kitchen","Habesha Table","Green Fork","Bole Garden Cafe","Kazanchis Corner","Blue Nile Kitchen","Mekdes Coffee House","Piassa Heritage Cafe","Taitu Street Kitchen","CMC Family Restaurant","North Star Eatery","Family Oven"];
  string[] areas = ["Bole","Bole","Bole","Bole","Kazanchis","Kazanchis","Kazanchis","Piassa","Piassa","CMC","CMC","CMC"];
  decimal[] fees = [45,50,40,35,55,50,30,40,45,65,60,55];
  string[][] menuNames = [
   ["Shiro","Misir Wot","Doro Wot","Tibs","Injera","Tej"],
   ["Kitfo","Gomen","Kik Alicha","Firfir","Injera","Coffee"],
   ["Vegetable Pasta","Salad","Falafel","Lentil Soup","Fresh Juice","Fruit Bowl"],
   ["Omelette","Chechebsa","Ful","Macchiato","Cake","Club Sandwich"],
   ["Beef Tibs","Special Kitfo","Shiro","Gomen","Rice","Soft Drink"],
   ["Doro Wot","Siga Tibs","Misir Wot","Azifa","Injera","Buna"],
   ["Macchiato","Espresso","Latte","Sambusa","Dabo","Carrot Cake"],
   ["Ful","Fasolia","Pasta","Tuna Sandwich","Tea","Baklava"],
   ["Special Tibs","Kitfo","Shiro","Timatim Fitfit","Injera","Honey Wine"],
   ["Doro Wot","Tibs","Shiro","Rice","Juice","Baklava"],
   ["Kitfo","Gomen","Misir Wot","Pasta","Coffee","Fruit Salad"],
   ["Chicken Sandwich","Beef Burger","Cheese Pizza","Garlic Bread","Lemonade","Chocolate Cake"]
  ];
  decimal[][] prices = [
   [250,250,700,700,50,180],[850,180,240,280,50,60],[390,220,360,190,130,170],
   [260,280,220,65,160,340],[760,900,250,180,150,70],[720,780,250,200,50,60],
   [65,55,110,90,80,170],[220,240,350,280,45,190],[780,850,250,190,50,180],
   [720,700,250,160,130,190],[850,180,250,380,60,170],[320,480,520,150,110,180]
  ];
  string[] categories = ["Vegan","Vegan","Main","Main","Side","Drink"];
  var result = new List<Restaurant>();
  for(int i=0;i<names.Length;i++) {
   var r = new Restaurant { Id=i+1, Name=names[i], Area=areas[i], DeliveryFee=fees[i], OwnerPhone=$"09110000{i+1:00}", CommissionRate=0.10m+(i%4)*0.01m };
   for(int j=0;j<6;j++) r.MenuItems.Add(new MenuItem((i+1)*10+j+1,menuNames[i][j],categories[j],prices[i][j]));
   result.Add(r);
  }
  return result;
 }
 public Result<(IReadOnlyList<Restaurant> Items, int TotalCount)> Search(RestaurantQuery q) {
  IEnumerable<Restaurant> query=_restaurants;
  var areas=q.Areas.Where(x=>!string.IsNullOrWhiteSpace(x)).Select(x=>x.Trim()).ToHashSet(StringComparer.OrdinalIgnoreCase);
  if(areas.Count>0) query=query.Where(r=>areas.Contains(r.Area));
  else if(!string.IsNullOrWhiteSpace(q.Area)) query=query.Where(r=>r.Area.Equals(q.Area.Trim(),StringComparison.OrdinalIgnoreCase));
  var filtered=query.OrderBy(r=>r.Id).ToList();
  _logger.LogDebug("Searched restaurants. ResultCount: {ResultCount}; Page: {Page}; Limit: {Limit}; CorrelationId: {CorrelationId}", filtered.Count, q.Page, q.Limit, CorrelationId);
  return Result<(IReadOnlyList<Restaurant>, int)>.Success((filtered.Skip((q.Page-1)*q.Limit).Take(q.Limit).ToList(),filtered.Count));
 }
 public Result<Restaurant> GetById(int id) {
  var restaurant=_restaurants.FirstOrDefault(r=>r.Id==id);
  if (restaurant is null) {
   _logger.LogWarning("Restaurant was not found. RestaurantId: {RestaurantId}; CorrelationId: {CorrelationId}", id, CorrelationId);
   return Result<Restaurant>.Failure("RESTAURANT_NOT_FOUND",$"Restaurant {id} was not found.");
  }
  _logger.LogDebug("Retrieved restaurant {RestaurantId}. CorrelationId: {CorrelationId}", id, CorrelationId);
  return Result<Restaurant>.Success(restaurant);
 }
 public Result<(IReadOnlyList<MenuItem> Items, int TotalCount)> GetMenuByRestaurantId(int id,int page,int limit) {
  var found=GetById(id);
  if(!found.IsSuccess) return Result<(IReadOnlyList<MenuItem>,int)>.Failure(found.Error!.Code,found.Error.Message);
  var all=found.Value!.MenuItems.OrderBy(x=>x.Id).ToList();
  return Result<(IReadOnlyList<MenuItem>,int)>.Success((all.Skip((page-1)*limit).Take(limit).ToList(),all.Count));
 }
}
