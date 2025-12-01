

## 🚀 Getting Started

### 📋 Prerequisites

Before you begin, ensure you have the following installed:

- 🔧 [.NET 8.0 SDK](https://dotnet.microsoft.com/download/dotnet/8.0) or later
- 💻 A code editor (Visual Studio, VS Code, or JetBrains Rider)
- 🌐 A modern web browser

### ⚙️ Installation

1. **📥 Clone the repository**
   ```bash
   git clone <repository-url>
   cd Assignment_02_done
   ```

2. **📦 Restore dependencies**
   ```bash
   dotnet restore
   ```

3. **🔨 Build the project**
   ```bash
   dotnet build
   ```

4. **🗄️ Update the database**
   ```bash
   dotnet ef database update
   ```

5. **🚀 Run the application**
   ```bash
   dotnet run
   ```

6. **🌐 Open your browser**
   Navigate to `http://localhost:5000` or `https://localhost:5001`

### 🔐 Default Login Credentials

> **👑 Store Owner Access**
> - **📧 Email**: `owner@easygames.com`
> - **🔑 Password**: `Owner123!`

---

## 📖 Usage

### 🏪 **For Store Owners**
Access the admin dashboard to:
- ✅ Manage product inventory and pricing
- 👀 Monitor customer information and behavior
- 📊 Track sales performance and analytics
- 🎛️ Configure shop settings and proprietors

### 🛍️ **For Customers**
Enjoy a seamless shopping experience:
- 🔍 Browse products by category or search
- 🛒 Add items to cart and manage quantities
- 👤 Create accounts and update profiles
- 📦 Track order status and history

### 🏬 **For Shop Proprietors**
Manage your shop efficiently:
- 📊 Monitor inventory levels in real-time
- 💳 Process in-store sales via POS system
- 📈 Generate sales reports and analytics
- ⚡ Update stock with intuitive controls

---

## 🏗️ Project Structure

```
📁 Assignment_02_done/
├── 📁 Controllers/          # Request handlers and business logic
├── 📁 Models/              # Data models and database context
├── 📁 Views/               # Razor templates and UI components
├── 📁 ViewModels/          # Data transfer objects for views
├── 📁 Data/                # Database configurations and seeders
├── 📁 wwwroot/             # Static files (CSS, JS, images)
├── 📁 Migrations/          # Entity Framework migrations
└── 📄 Program.cs           # Application entry point
```

---

## 🎨 Customization

Personalize your Easy Games platform:

- 🏷️ **Add Categories**: Extend the Product model with new categories
- 🎨 **Modify Styles**: Update CSS files for custom branding
- 🗄️ **Database Changes**: Use Entity Framework migrations for schema updates
- 🔧 **Configuration**: Adjust settings in `appsettings.json`

---

## 🔮 Future Enhancements

Planned features for upcoming releases:

- [ ] 📧 **Email Notifications** - Order confirmations and status updates
- [ ] 💳 **Payment Gateway** - Stripe, PayPal, and other payment integrations
- [ ] ⭐ **Review System** - Customer ratings and product feedback
- [ ] 🚨 **Inventory Alerts** - Low stock notifications and automation
- [ ] 🔍 **Advanced Search** - Filters, sorting, and smart suggestions
- [ ] ❤️ **Wishlist Feature** - Save products for later purchase
- [ ] 📱 **Mobile App** - iOS and Android companion apps
- [ ] 🤖 **AI Recommendations** - Personalized product suggestions

---

