import { useEffect, useState } from "react";
import {
  Plus,
  RefreshCw,
  Filter,
  Eye,
  ShoppingCart,
  ChevronLeft,
  ChevronRight,
} from "lucide-react";

import orderService from "../services/orderService";
import customerService from "../services/customerService";

import OrderStatusBadge from "../components/OrderStatusBadge";
import CreateOrderModal from "../components/CreateOrderModal";
import OrderDetailModal from "../components/OrderDetailModal";

import formatCurrency from "../utils/formatCurrency";
import formatDate from "../utils/formatDate";

const initialFilters = {
  customerId: "",
  status: "",
  fromDate: "",
  toDate: "",
};

const statuses = ["Pending", "Confirmed", "Shipped", "Delivered", "Cancelled"];

const inputClass =
  "w-full rounded-lg border border-slate-300 bg-white px-3 py-2.5 text-sm outline-none focus:border-blue-500 focus:ring-2 focus:ring-blue-100";

export default function OrdersPage() {
  // Data
  const [orders, setOrders] = useState([]);
  const [customers, setCustomers] = useState([]);

  // Loading and messages
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState("");
  const [successMessage, setSuccessMessage] = useState("");

  // Filters
  const [filters, setFilters] = useState({
    ...initialFilters,
  });

  const [appliedFilters, setAppliedFilters] = useState({
    ...initialFilters,
  });

  // Pagination
  const [page, setPage] = useState(1);
  const [pageSize, setPageSize] = useState(10);
  const [totalCount, setTotalCount] = useState(0);
  const [totalPages, setTotalPages] = useState(0);

  // Refresh
  const [refreshKey, setRefreshKey] = useState(0);

  // Modal
  const [showCreateModal, setShowCreateModal] = useState(false);
  const [selectedOrderId, setSelectedOrderId] = useState(null);

  // Load customers
  useEffect(() => {
    let active = true;

    const loadCustomers = async () => {
      try {
        const data = await customerService.getAll();

        if (active) {
          setCustomers(data);
        }
      } catch (err) {
        if (active) {
          setError(err.response?.data?.message || "Failed to load customers.");
        }
      }
    };

    loadCustomers();

    return () => {
      active = false;
    };
  }, []);

  // Load orders
  useEffect(() => {
    let active = true;

    const loadOrders = async () => {
      try {
        const params = {
          page,
          pageSize,
        };

        if (appliedFilters.customerId) {
          params.customerId = Number(appliedFilters.customerId);
        }

        if (appliedFilters.status) {
          params.status = appliedFilters.status;
        }

        if (appliedFilters.fromDate) {
          params.fromDate = appliedFilters.fromDate;
        }

        if (appliedFilters.toDate) {
          params.toDate = appliedFilters.toDate;
        }

        const data = await orderService.getAll(params);

        if (active) {
          setOrders(data.items || []);
          setTotalCount(data.totalCount || 0);
          setTotalPages(data.totalPages || 0);
        }
      } catch (err) {
        if (active) {
          setError(err.response?.data?.message || "Failed to load orders.");
        }
      } finally {
        if (active) {
          setLoading(false);
        }
      }
    };

    loadOrders();

    return () => {
      active = false;
    };
  }, [page, pageSize, appliedFilters, refreshKey]);

  // Change filter input
  const handleFilterChange = (event) => {
    const { name, value } = event.target;

    setFilters((previous) => ({
      ...previous,
      [name]: value,
    }));
  };

  // Apply filters
  const handleApplyFilters = (event) => {
    event.preventDefault();

    setError("");
    setSuccessMessage("");

    if (
      filters.fromDate &&
      filters.toDate &&
      filters.fromDate > filters.toDate
    ) {
      setError("From date cannot be greater than to date.");

      return;
    }

    setLoading(true);
    setPage(1);
    setAppliedFilters({ ...filters });
  };

  // Reset filters
  const handleResetFilters = () => {
    setError("");
    setSuccessMessage("");
    setLoading(true);

    setFilters({ ...initialFilters });
    setAppliedFilters({ ...initialFilters });
    setPage(1);
  };

  // Refresh orders
  const handleRefresh = () => {
    setError("");
    setLoading(true);

    setRefreshKey((previous) => previous + 1);
  };

  // Change page
  const handlePageChange = (newPage) => {
    if (newPage < 1 || newPage > totalPages || newPage === page) {
      return;
    }

    setError("");
    setLoading(true);
    setPage(newPage);
  };

  // Change page size
  const handlePageSizeChange = (event) => {
    setError("");
    setLoading(true);

    setPageSize(Number(event.target.value));
    setPage(1);
  };

  // Open create order modal
  const handleOpenCreateModal = () => {
    setError("");
    setSuccessMessage("");
    setShowCreateModal(true);
  };

  // After order created successfully
  const handleCreateSuccess = (order) => {
    setShowCreateModal(false);

    setSuccessMessage(`Order ${order.code} created successfully.`);

    setFilters({ ...initialFilters });
    setAppliedFilters({ ...initialFilters });

    setPage(1);
    handleRefresh();
  };

  // Pagination information
  const startRow = totalCount === 0 ? 0 : (page - 1) * pageSize + 1;

  const endRow = Math.min(page * pageSize, totalCount);

  return (
    <div className="space-y-6">
      {/* Page Header */}
      <div className="flex flex-wrap items-center justify-between gap-4">
        <div>
          <h1 className="text-3xl font-bold text-slate-900">Orders</h1>

          <p className="mt-2 text-slate-500">
            Manage and track customer orders.
          </p>
        </div>

        <div className="flex items-center gap-3">
          {/* Refresh Button */}
          <button
            type="button"
            onClick={handleRefresh}
            disabled={loading}
            className="flex items-center gap-2 rounded-lg border border-slate-200 bg-white px-4 py-2.5 text-sm font-medium text-slate-700 hover:bg-slate-50 disabled:opacity-50"
          >
            <RefreshCw size={18} className={loading ? "animate-spin" : ""} />
            Refresh
          </button>

          {/* Create Order Button */}
          <button
            type="button"
            onClick={handleOpenCreateModal}
            disabled={customers.length === 0}
            className="flex items-center gap-2 rounded-lg bg-blue-600 px-4 py-2.5 text-sm font-medium text-white hover:bg-blue-700 disabled:opacity-50"
          >
            <Plus size={18} />
            Create Order
          </button>
        </div>
      </div>

      {/* Success Message */}
      {successMessage && (
        <div className="flex items-center justify-between gap-4 rounded-lg border border-green-200 bg-green-50 px-4 py-3 text-sm text-green-700">
          <span className="break-all">{successMessage}</span>

          <button
            type="button"
            onClick={() => setSuccessMessage("")}
            className="font-medium"
          >
            Dismiss
          </button>
        </div>
      )}

      {/* Error Message */}
      {error && (
        <div className="flex items-center justify-between gap-4 rounded-lg border border-red-200 bg-red-50 px-4 py-3 text-sm text-red-700">
          <span>{error}</span>

          <button
            type="button"
            onClick={() => setError("")}
            className="font-medium"
          >
            Dismiss
          </button>
        </div>
      )}

      {/* Filters */}
      <div className="rounded-xl border border-slate-200 bg-white p-5 shadow-sm">
        <div className="mb-5 flex items-center gap-2">
          <Filter size={20} className="text-blue-600" />

          <h2 className="font-semibold text-slate-900">Filters</h2>
        </div>

        <form onSubmit={handleApplyFilters}>
          <div className="grid grid-cols-1 gap-4 sm:grid-cols-2 lg:grid-cols-4">
            {/* Customer Filter */}
            <div>
              <label
                htmlFor="filter-customer"
                className="mb-2 block text-sm font-medium text-slate-700"
              >
                Customer
              </label>

              <select
                id="filter-customer"
                name="customerId"
                value={filters.customerId}
                onChange={handleFilterChange}
                className={inputClass}
              >
                <option value="">All Customers</option>

                {customers.map((customer) => (
                  <option key={customer.id} value={customer.id}>
                    {customer.name}
                  </option>
                ))}
              </select>
            </div>

            {/* Status Filter */}
            <div>
              <label
                htmlFor="filter-status"
                className="mb-2 block text-sm font-medium text-slate-700"
              >
                Status
              </label>

              <select
                id="filter-status"
                name="status"
                value={filters.status}
                onChange={handleFilterChange}
                className={inputClass}
              >
                <option value="">All Statuses</option>

                {statuses.map((status) => (
                  <option key={status} value={status}>
                    {status}
                  </option>
                ))}
              </select>
            </div>

            {/* From Date */}
            <div>
              <label
                htmlFor="filter-from-date"
                className="mb-2 block text-sm font-medium text-slate-700"
              >
                From Date
              </label>

              <input
                id="filter-from-date"
                type="date"
                name="fromDate"
                value={filters.fromDate}
                onChange={handleFilterChange}
                className={inputClass}
              />
            </div>

            {/* To Date */}
            <div>
              <label
                htmlFor="filter-to-date"
                className="mb-2 block text-sm font-medium text-slate-700"
              >
                To Date
              </label>

              <input
                id="filter-to-date"
                type="date"
                name="toDate"
                value={filters.toDate}
                onChange={handleFilterChange}
                className={inputClass}
              />
            </div>
          </div>

          {/* Filter Buttons */}
          <div className="mt-5 flex justify-end gap-3">
            <button
              type="button"
              onClick={handleResetFilters}
              className="rounded-lg border border-slate-300 px-4 py-2.5 text-sm font-medium text-slate-700 hover:bg-slate-50"
            >
              Reset
            </button>

            <button
              type="submit"
              className="rounded-lg bg-blue-600 px-4 py-2.5 text-sm font-medium text-white hover:bg-blue-700"
            >
              Apply Filters
            </button>
          </div>
        </form>
      </div>

      {/* Order List */}
      <div className="overflow-hidden rounded-xl border border-slate-200 bg-white shadow-sm">
        {/* Table Header */}
        <div className="flex items-center justify-between border-b border-slate-200 px-5 py-4">
          <div className="flex items-center gap-2">
            <ShoppingCart size={20} className="text-blue-600" />

            <h2 className="font-semibold text-slate-900">Order List</h2>
          </div>

          <span className="text-sm text-slate-500">{totalCount} orders</span>
        </div>

        {/* Table */}
        <div className="overflow-x-auto">
          <table className="w-full whitespace-nowrap text-left text-sm">
            <thead className="bg-slate-50 text-slate-600">
              <tr>
                <th className="px-5 py-4 font-semibold">No.</th>

                <th className="px-5 py-4 font-semibold">Order Code</th>

                <th className="px-5 py-4 font-semibold">Customer</th>

                <th className="px-5 py-4 font-semibold">Order Date</th>

                <th className="px-5 py-4 text-right font-semibold">
                  Total Amount
                </th>

                <th className="px-5 py-4 text-center font-semibold">Status</th>

                <th className="px-5 py-4 text-center font-semibold">Action</th>
              </tr>
            </thead>

            <tbody className="divide-y divide-slate-100">
              {loading ? (
                <tr>
                  <td
                    colSpan={7}
                    className="px-5 py-12 text-center text-slate-500"
                  >
                    Loading orders...
                  </td>
                </tr>
              ) : orders.length === 0 ? (
                <tr>
                  <td
                    colSpan={7}
                    className="px-5 py-12 text-center text-slate-500"
                  >
                    No orders found.
                  </td>
                </tr>
              ) : (
                orders.map((order, index) => (
                  <tr key={order.id} className="hover:bg-slate-50">
                    {/* Row Number */}
                    <td className="px-5 py-5 text-slate-500">
                      {(page - 1) * pageSize + index + 1}
                    </td>

                    {/* Order Code */}
                    <td className="px-5 py-5">
                      <span
                        title={order.code}
                        className="block max-w-48 truncate font-medium text-blue-600"
                      >
                        {order.code}
                      </span>
                    </td>

                    {/* Customer */}
                    <td className="px-5 py-5 text-slate-700">
                      {order.customerName}
                    </td>

                    {/* Order Date */}
                    <td className="px-5 py-5 text-slate-600">
                      {formatDate(order.createdAt)}
                    </td>

                    {/* Total Amount */}
                    <td className="px-5 py-5 text-right font-medium text-slate-800">
                      {formatCurrency(order.totalAmount)}
                    </td>

                    {/* Status */}
                    <td className="px-5 py-5 text-center">
                      <OrderStatusBadge status={order.status} />
                    </td>

                    {/* Action */}
                    {/* Action */}
                    <td className="px-5 py-5 text-center">
                      <button
                        type="button"
                        onClick={() => setSelectedOrderId(order.id)}
                        title="View order detail"
                        aria-label="View order detail"
                        className="rounded-lg p-2 text-blue-600 hover:bg-blue-50"
                      >
                        <Eye size={18} />
                      </button>
                    </td>
                  </tr>
                ))
              )}
            </tbody>
          </table>
        </div>

        {/* Pagination */}
        <div className="flex flex-wrap items-center justify-between gap-4 border-t border-slate-200 px-5 py-4">
          <div className="flex items-center gap-3">
            <span className="text-sm text-slate-500">Rows per page:</span>

            <select
              value={pageSize}
              onChange={handlePageSizeChange}
              disabled={loading}
              className="rounded-lg border border-slate-300 bg-white px-3 py-2 text-sm"
            >
              <option value={5}>5</option>
              <option value={10}>10</option>
              <option value={20}>20</option>
              <option value={50}>50</option>
            </select>
          </div>

          <div className="flex items-center gap-3">
            <span className="text-sm text-slate-500">
              Showing {startRow}-{endRow} of {totalCount}
            </span>

            {/* Previous Page */}
            <button
              type="button"
              onClick={() => handlePageChange(page - 1)}
              disabled={page <= 1 || loading}
              aria-label="Previous page"
              className="rounded-lg border border-slate-200 p-2 text-slate-600 hover:bg-slate-50 disabled:opacity-40"
            >
              <ChevronLeft size={18} />
            </button>

            {/* Current Page */}
            <span className="rounded-lg bg-blue-50 px-4 py-2 text-sm font-medium text-blue-600">
              {page}
            </span>

            {/* Next Page */}
            <button
              type="button"
              onClick={() => handlePageChange(page + 1)}
              disabled={page >= totalPages || loading}
              aria-label="Next page"
              className="rounded-lg border border-slate-200 p-2 text-slate-600 hover:bg-slate-50 disabled:opacity-40"
            >
              <ChevronRight size={18} />
            </button>
          </div>
        </div>
      </div>

      {/* Create Order Modal */}
      {/* Create Order Modal */}
      {showCreateModal && (
        <CreateOrderModal
          customers={customers}
          onClose={() => setShowCreateModal(false)}
          onSuccess={handleCreateSuccess}
        />
      )}

      {/* Order Detail Modal */}
      {selectedOrderId && (
        <OrderDetailModal
          key={selectedOrderId}
          orderId={selectedOrderId}
          onClose={() => setSelectedOrderId(null)}
          onSuccess={handleRefresh}
        />
      )}
    </div>
  );
}
