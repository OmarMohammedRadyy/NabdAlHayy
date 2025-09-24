# Nabd Al-Hayy - Technical Testing Guide

## Quick Start Testing Checklist

### ✅ 1. Application Startup Test
```bash
# Verify application is running
curl -k https://localhost:7000
# Expected: Homepage loads successfully
```

### ✅ 2. Database Connection Test
- Navigate to any page - if no database errors appear, connection is working
- Check: `https://localhost:7000` loads without SQL exceptions

### ✅ 3. Authentication System Test

#### Register New Users
1. **Customer Registration**: `/Account/Register`
   - Email: `customer@test.com`
   - Password: `Customer@123`
   - Role: Customer

2. **Store Owner Registration**: `/Account/Register`
   - Email: `storeowner@test.com` 
   - Password: `StoreOwner@123`
   - Role: Store Owner

3. **Admin Access**: `/Account/Login`
   - Create admin manually or use default admin credentials

#### Login Tests
```
Customer Login → Redirects to: /
Store Owner Login → Redirects to: /Store
Admin Login → Redirects to: /Admin
```

### ✅ 4. Role-Based Access Control Test

#### Test Access Restrictions
```bash
# Without login - should redirect to login
curl -k https://localhost:7000/Admin
curl -k https://localhost:7000/Store

# With wrong role - should show access denied
# Login as Customer, then try:
curl -k https://localhost:7000/Admin
curl -k https://localhost:7000/Store
```

### ✅ 5. Core Functionality Tests

#### Store Management (Store Owner Role)
1. **Setup Store**: `/Store/Setup`
   - Store Name: "Test Store"
   - Address: "123 Test Street"
   - Phone: "0501234567"

2. **Add Products**: `/Store/Products/Create`
   - Product Name: "Test Product"
   - Price: 25.50
   - Stock: 100

3. **Manage Inventory**: `/Store/Inventory`
   - Update stock quantities
   - Toggle product availability

#### Customer Experience
1. **Browse Stores**: `/`
   - View store listings
   - Search for stores
   - View store details

2. **Product Browsing**: `/Store/Details/{id}`
   - View products in store
   - Add to cart functionality
   - View product details

3. **Order Process**: `/Order/Create`
   - Add items to cart
   - Proceed to checkout
   - Complete order

#### Admin Management
1. **User Management**: `/Admin/Users`
   - View all users
   - Filter by role
   - View user details

2. **Store Management**: `/Admin/Stores`
   - View all stores
   - Approve/reject stores
   - View store statistics

3. **Order Management**: `/Admin/Orders`
   - View all orders
   - Filter by status/date
   - View order details

### ✅ 6. Real-time Features Test (SignalR)

#### Order Status Updates
1. **Setup**: Open two browser windows
   - Window 1: Customer logged in
   - Window 2: Store owner logged in

2. **Test Flow**:
   - Customer creates order (Window 1)
   - Store owner updates order status (Window 2)
   - Verify real-time notification appears (Window 1)

3. **Expected Behavior**:
   - Order status changes instantly without page refresh
   - Notifications appear in real-time

### ✅ 7. API Endpoints Test

#### Test with curl or Postman
```bash
# Get stores list
curl -k -X GET "https://localhost:7000/api/stores" \
     -H "Accept: application/json"

# Get store details
curl -k -X GET "https://localhost:7000/api/stores/1" \
     -H "Accept: application/json"

# Search products
curl -k -X GET "https://localhost:7000/api/products?search=test" \
     -H "Accept: application/json"
```

### ✅ 8. Database Seeding Test

#### Enable Test Data (Optional)
1. Uncomment seeding code in `Program.cs`
2. Restart application
3. Verify test data appears:
   - Sample stores
   - Sample products
   - Sample users

### ✅ 9. Error Handling Test

#### Test Error Scenarios
1. **Invalid URLs**: `/nonexistent-page`
   - Should show 404 error page

2. **Unauthorized Access**: `/Admin` (without login)
   - Should redirect to login

3. **Database Errors**: Simulate DB disconnect
   - Should show appropriate error messages

### ✅ 10. Mobile Responsiveness Test

#### Test Different Screen Sizes
1. **Desktop**: 1920x1080
2. **Tablet**: 768x1024
3. **Mobile**: 375x667

#### Verify Features Work:
- Navigation menu
- Forms submission
- Data tables
- Modal dialogs

### ✅ 11. Performance Test

#### Load Testing
```bash
# Simple load test with curl
for i in {1..50}; do
  curl -k https://localhost:7000 &
done
wait
```

#### Check Performance Metrics:
- Page load times < 2 seconds
- Database query performance
- Memory usage stable
- No memory leaks

### ✅ 12. Security Test

#### Basic Security Checks
1. **HTTPS Enforcement**: All pages use HTTPS
2. **CSRF Protection**: Forms have anti-forgery tokens
3. **Input Validation**: Test with malicious input
4. **SQL Injection**: Test search fields with SQL code

### ✅ 13. Integration Test Scenarios

#### Complete User Journey
1. **New Customer Registration**
   - Register → Login → Browse → Add to Cart → Order

2. **Store Owner Journey**
   - Register → Setup Store → Add Products → Manage Orders

3. **Admin Journey**
   - Login → Approve Store → Monitor Orders → Manage Users

## Common Issues and Solutions

### Issue: Application Won't Start
**Symptoms**: Exception on startup
**Solutions**:
1. Check database connection string in `appsettings.json`
2. Ensure SQL Server is running
3. Run `dotnet ef database update`

### Issue: Login Not Working
**Symptoms**: Credentials rejected
**Solutions**:
1. Verify user exists in database
2. Check password requirements
3. Verify Identity configuration

### Issue: Pages Not Loading
**Symptoms**: 404 or routing errors
**Solutions**:
1. Check controller and action names
2. Verify area routing configuration
3. Check `Program.cs` routing setup

### Issue: SignalR Not Working
**Symptoms**: No real-time updates
**Solutions**:
1. Check browser console for JavaScript errors
2. Verify SignalR hub configuration
3. Test with multiple browsers

## Test Data Examples

### Sample Users
```
Admin: admin@nabdalhayy.com / Admin@123
Store Owner: store1@nabdalhayy.com / Store@123
Customer: customer1@example.com / Customer@123
```

### Sample Store Data
```
Store Name: مطعم الأصالة
Description: مأكولات عربية أصيلة
Phone: 0112345678
Address: الرياض، حي العليا
```

### Sample Products
```
Product: كبسة لحم
Price: 45.00 SAR
Category: المأكولات
Stock: 50 units
```

## Automated Testing Setup

### Unit Tests
```bash
# Run unit tests
dotnet test

# Run with coverage
dotnet test --collect:"XPlat Code Coverage"
```

### Integration Tests
```bash
# Create integration test project
dotnet new xunit -n NabdAlHayy.IntegrationTests
dotnet add reference ../NabdAlHayy.Web

# Run integration tests
dotnet test NabdAlHayy.IntegrationTests
```

## Monitoring and Logging

### Enable Detailed Logging
```json
// appsettings.json
{
  "Logging": {
    "LogLevel": {
      "Default": "Debug",
      "Microsoft.AspNetCore": "Warning",
      "Microsoft.EntityFrameworkCore": "Information"
    }
  }
}
```

### Monitor Performance
- Use Application Insights (if configured)
- Monitor SQL Server performance
- Check memory and CPU usage
- Monitor response times

## Production Readiness Checklist

### Before Deployment
- [ ] All tests passing
- [ ] Security scan completed
- [ ] Performance benchmarks met
- [ ] Database optimized
- [ ] Error handling comprehensive
- [ ] Logging configured
- [ ] Backup strategy in place
- [ ] Monitoring setup
- [ ] SSL certificate configured
- [ ] Environment variables set

This testing guide ensures the Nabd Al-Hayy platform is thoroughly tested and ready for production use.