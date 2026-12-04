import { useEffect, useState } from "react";
import { Package, RefreshCw } from "lucide-react";

import productService from "../services/productService";
import formatCurrency from "../utils/formatCurrency";

export default function ProductsPage() {
  const [products, setProducts] = useState([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState("");
  const [refreshKey, setRefreshKey] = useState(0);

  const fetchProducts = () => {
    setLoading(true);
    setError("");
    setRefreshKey((prev) => prev + 1);
  };

  useEffect(() => {
    let ignore = false;

    const loadProducts = async () => {
      try {
        const data = await productService.getAll();

        if (!ignore) {
          setProducts(data);
        }
      } catch (err) {
        if (!ignore) {
          setError(
            err.response?.data?.message || "Failed to retrieve products.",
          );
        }
      } finally {
        if (!ignore) {
          setLoading(false);
        }
      }
    };

    loadProducts();

    return () => {
      ignore = true;
    };
  }, [refreshKey]);

  const totalStock = products.reduce(
    (total, product) => total + product.stockQuantity,
    0,
  );

  return (
    <div className="space-y-6">
      {/* Page Header */}
      <div className="flex flex-wrap items-center justify-between gap-4">
        <div>
          <h1 className="text-3xl font-bold text-slate-900">Products</h1>

          <p className="mt-1 text-slate-500">
            View available products and current inventory.
          </p>
        </div>

        <button
          onClick={fetchProducts}
          disabled={loading}
          className="flex items-center gap-2 rounded-lg border
                     border-slate-200 bg-white px-4 py-2.5
                     text-sm font-medium text-slate-700
                     hover:bg-slate-50 disabled:opacity-50"
        >
          <RefreshCw size={17} className={loading ? "animate-spin" : ""} />
          Refresh
        </button>
      </div>

      {/* Summary Cards */}
      <div className="grid gap-4 sm:grid-cols-2">
        <div className="rounded-xl border border-slate-200 bg-white p-5 shadow-sm">
          <p className="text-sm text-slate-500">Total Products</p>

          <p className="mt-2 text-3xl font-bold text-slate-900">
            {products.length}
          </p>
        </div>

        <div className="rounded-xl border border-slate-200 bg-white p-5 shadow-sm">
          <p className="text-sm text-slate-500">Total Stock</p>

          <p className="mt-2 text-3xl font-bold text-slate-900">{totalStock}</p>
        </div>
      </div>

      {/* Error Message */}
      {error && (
        <div className="rounded-lg border border-red-200 bg-red-50 p-4 text-sm text-red-600">
          {error}
        </div>
      )}

      {/* Product Table */}
      <div className="overflow-hidden rounded-xl border border-slate-200 bg-white shadow-sm">
        <div className="flex items-center gap-2 border-b border-slate-200 px-6 py-4">
          <Package size={20} className="text-blue-600" />

          <h2 className="font-semibold text-slate-900">Product Inventory</h2>
        </div>

        {loading ? (
          <div className="p-10 text-center text-slate-500">
            Loading products...
          </div>
        ) : products.length === 0 ? (
          <div className="p-10 text-center text-slate-500">
            No products found.
          </div>
        ) : (
          <div className="overflow-x-auto">
            <table className="w-full text-left text-sm">
              <thead className="bg-slate-50 text-slate-600">
                <tr>
                  <th className="px-6 py-4">No.</th>
                  <th className="px-6 py-4">Product Code</th>
                  <th className="px-6 py-4">Product Name</th>
                  <th className="px-6 py-4 text-right">Price</th>
                  <th className="px-6 py-4 text-center">Stock</th>
                  <th className="px-6 py-4 text-center">Availability</th>
                </tr>
              </thead>

              <tbody className="divide-y divide-slate-100">
                {products.map((product, index) => (
                  <tr key={product.id} className="hover:bg-slate-50">
                    <td className="px-6 py-4 text-slate-500">{index + 1}</td>

                    <td className="px-6 py-4 font-medium text-blue-600">
                      {product.code}
                    </td>

                    <td className="px-6 py-4 font-medium text-slate-900">
                      {product.name}
                    </td>

                    <td className="px-6 py-4 text-right text-slate-700">
                      {formatCurrency(product.price)}
                    </td>

                    <td className="px-6 py-4 text-center font-medium">
                      {product.stockQuantity}
                    </td>

                    <td className="px-6 py-4 text-center">
                      <span
                        className={`rounded-full px-3 py-1 text-xs font-medium ${
                          product.stockQuantity === 0
                            ? "bg-red-100 text-red-700"
                            : product.stockQuantity <= 5
                              ? "bg-amber-100 text-amber-700"
                              : "bg-green-100 text-green-700"
                        }`}
                      >
                        {product.stockQuantity === 0
                          ? "Out of Stock"
                          : product.stockQuantity <= 5
                            ? "Low Stock"
                            : "In Stock"}
                      </span>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}
      </div>
    </div>
  );
}
