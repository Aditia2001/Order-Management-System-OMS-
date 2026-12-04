import { NavLink, useNavigate } from "react-router-dom";
import { Package, ShoppingCart, Boxes, LogOut, UserCircle } from "lucide-react";

import useAuth from "../hooks/useAuth";

export default function Navbar() {
  const { user, logout } = useAuth();
  const navigate = useNavigate();

  const handleLogout = () => {
    logout();
    navigate("/login", { replace: true });
  };

  const navLinkClass = ({ isActive }) =>
    `flex items-center gap-2 rounded-lg px-4 py-2
    text-sm font-medium transition-colors ${
      isActive
        ? "bg-blue-50 text-blue-600"
        : "text-slate-600 hover:bg-slate-100"
    }`;

  return (
    <header className="sticky top-0 z-40 border-b border-slate-200 bg-white">
      <div className="mx-auto flex min-h-16 max-w-7xl flex-wrap items-center justify-between gap-3 px-6 py-3">
        {/* Brand */}
        <NavLink to="/orders" className="flex items-center gap-3">
          <div className="rounded-xl bg-blue-600 p-2.5 text-white">
            <Package size={24} />
          </div>

          <div>
            <h1 className="text-lg font-bold text-slate-900">OMS</h1>
            <p className="text-xs text-slate-500">Order Management System</p>
          </div>
        </NavLink>

        {/* Navigation */}
        <nav className="flex items-center gap-2">
          <NavLink to="/orders" className={navLinkClass}>
            <ShoppingCart size={18} />
            Orders
          </NavLink>

          <NavLink to="/products" className={navLinkClass}>
            <Boxes size={18} />
            Products
          </NavLink>
        </nav>

        {/* User & Logout */}
        <div className="flex items-center gap-4">
          <div className="flex items-center gap-2 text-slate-600">
            <UserCircle size={24} />

            <span className="text-sm font-medium">{user?.username}</span>
          </div>

          <div className="h-6 w-px bg-slate-200" />

          <button
            type="button"
            onClick={handleLogout}
            className="flex cursor-pointer items-center gap-2 rounded-lg px-3 py-2 text-sm font-medium text-red-600 transition-colors hover:bg-red-50"
          >
            <LogOut size={18} />
            Logout
          </button>
        </div>
      </div>
    </header>
  );
}
