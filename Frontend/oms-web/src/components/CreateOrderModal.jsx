import { useEffect, useRef, useState } from "react";
import { X, Plus, Trash2, LoaderCircle } from "lucide-react";

import productService from "../services/productService";
import orderService from "../services/orderService";
import formatCurrency from "../utils/formatCurrency";

const inputClass =
  "w-full rounded-lg border border-slate-300 bg-white px-3 py-2.5 text-sm outline-none focus:border-blue-500 focus:ring-2 focus:ring-blue-100";

const createEmptyItem = () => ({
  id: crypto.randomUUID(),
  productId: "",
  quantity: 1,
});

export default function CreateOrderModal({ customers, onClose, onSuccess }) {
  const [products, setProducts] = useState([]);
  const [customerId, setCustomerId] = useState("");
  const [shippingAddress, setShippingAddress] = useState("");

  const [items, setItems] = useState(() => [createEmptyItem()]);

  const [loading, setLoading] = useState(true);
  const [isSubmitting, setIsSubmitting] = useState(false);
  const [error, setError] = useState("");

  const submittingRef = useRef(false);
  const lastAttemptRef = useRef(null);
  const lastSubmitTimeRef = useRef(0);

  // Load products
  useEffect(() => {
    let active = true;

    const loadProducts = async () => {
      try {
        const data = await productService.getAll();

        if (active) {
          setProducts(data);
        }
      } catch (err) {
        if (active) {
          setError(err.response?.data?.message || "Failed to load products.");
        }
      } finally {
        if (active) {
          setLoading(false);
        }
      }
    };

    loadProducts();

    return () => {
      active = false;
    };
  }, []);

  // Find selected product
  const getProduct = (productId) => {
    return products.find((product) => product.id === Number(productId));
  };

  // Add item
  const handleAddItem = () => {
    setItems((previous) => [...previous, createEmptyItem()]);
  };

  // Remove item
  const handleRemoveItem = (id) => {
    setItems((previous) => previous.filter((item) => item.id !== id));
  };

  // Update item
  const handleItemChange = (id, field, value) => {
    setItems((previous) =>
      previous.map((item) =>
        item.id === id ? { ...item, [field]: value } : item,
      ),
    );
  };

  // Calculate subtotal
  const getSubtotal = (item) => {
    const product = getProduct(item.productId);

    return (product?.price || 0) * (Number(item.quantity) || 0);
  };

  // Calculate total amount
  const totalAmount = items.reduce(
    (total, item) => total + getSubtotal(item),
    0,
  );

  // Validate form
  const validateForm = () => {
    if (!customerId) {
      return "Please select a customer.";
    }

    if (!shippingAddress.trim()) {
      return "Shipping address is required.";
    }

    if (items.length === 0) {
      return "At least one product is required.";
    }

    const selectedProductIds = new Set();

    for (const item of items) {
      const product = getProduct(item.productId);
      const quantity = Number(item.quantity);

      if (!product) {
        return "Please select a product for each item.";
      }

      if (!Number.isInteger(quantity) || quantity <= 0) {
        return "Quantity must be a positive integer.";
      }

      if (selectedProductIds.has(product.id)) {
        return "Duplicate products are not allowed.";
      }

      selectedProductIds.add(product.id);

      if (quantity > product.stockQuantity) {
        return `Insufficient stock for ${product.name}.`;
      }
    }

    return "";
  };

  // Submit order
  const handleSubmit = async (event) => {
    event.preventDefault();

    // Prevent concurrent submissions
    if (submittingRef.current) return;

    // Prevent rapid repeated submissions
    const now = Date.now();

    if (now - lastSubmitTimeRef.current < 300) {
      return;
    }

    lastSubmitTimeRef.current = now;

    setError("");

    const validationError = validateForm();

    if (validationError) {
      setError(validationError);
      return;
    }

    const payload = {
      customerId: Number(customerId),
      shippingAddress: shippingAddress.trim(),
      items: items
        .map((item) => ({
          productId: Number(item.productId),
          quantity: Number(item.quantity),
        }))
        .sort((a, b) => a.productId - b.productId),
    };

    const payloadSignature = JSON.stringify(payload);

    // Reuse key when retrying the same payload
    if (
      !lastAttemptRef.current ||
      lastAttemptRef.current.signature !== payloadSignature
    ) {
      lastAttemptRef.current = {
        signature: payloadSignature,
        key: crypto.randomUUID(),
      };
    }

    const idempotencyKey = lastAttemptRef.current.key;

    submittingRef.current = true;
    setIsSubmitting(true);

    try {
      const order = await orderService.create(payload, idempotencyKey);

      onSuccess(order);
    } catch (err) {
      setError(
        err.response?.data?.message ||
          "Request failed. Please retry the same order.",
      );
    } finally {
      submittingRef.current = false;
      setIsSubmitting(false);
    }
  };

  const handleClose = () => {
    if (submittingRef.current) return;

    onClose();
  };

  return (
    <div className="fixed inset-0 z-50 flex items-center justify-center bg-black/50 p-4">
      <div
        role="dialog"
        aria-modal="true"
        aria-labelledby="create-order-title"
        className="flex max-h-[90vh] w-full max-w-3xl flex-col overflow-hidden rounded-xl bg-white shadow-xl"
      >
        {/* Header */}
        <div className="flex items-center justify-between border-b border-slate-200 px-6 py-5">
          <div>
            <h2
              id="create-order-title"
              className="text-xl font-bold text-slate-900"
            >
              Create Order
            </h2>

            <p className="mt-1 text-sm text-slate-500">
              Create a new customer order.
            </p>
          </div>

          <button
            type="button"
            onClick={handleClose}
            disabled={isSubmitting}
            aria-label="Close modal"
            className="rounded-lg p-2 text-slate-500 hover:bg-slate-100 disabled:opacity-50"
          >
            <X size={22} />
          </button>
        </div>

        {/* Form */}
        <form onSubmit={handleSubmit} className="flex min-h-0 flex-1 flex-col">
          <div className="space-y-5 overflow-y-auto p-6">
            {/* Error Message */}
            {error && (
              <div className="rounded-lg border border-red-200 bg-red-50 px-4 py-3 text-sm text-red-700">
                {error}
              </div>
            )}

            <fieldset
              disabled={isSubmitting || loading}
              className="min-w-0 space-y-5 disabled:opacity-70"
            >
              {/* Customer */}
              <div>
                <label
                  htmlFor="customer"
                  className="mb-2 block text-sm font-medium text-slate-700"
                >
                  Customer
                </label>

                <select
                  id="customer"
                  value={customerId}
                  onChange={(event) => setCustomerId(event.target.value)}
                  className={inputClass}
                  required
                >
                  <option value="">Select customer</option>

                  {customers.map((customer) => (
                    <option key={customer.id} value={customer.id}>
                      {customer.code} - {customer.name}
                    </option>
                  ))}
                </select>
              </div>

              {/* Shipping Address */}
              <div>
                <label
                  htmlFor="shipping-address"
                  className="mb-2 block text-sm font-medium text-slate-700"
                >
                  Shipping Address
                </label>

                <textarea
                  id="shipping-address"
                  rows={3}
                  value={shippingAddress}
                  onChange={(event) => setShippingAddress(event.target.value)}
                  placeholder="Enter shipping address"
                  className={inputClass}
                  required
                />
              </div>

              {/* Order Items Header */}
              <div className="flex items-center justify-between">
                <h3 className="font-semibold text-slate-900">Order Items</h3>

                <button
                  type="button"
                  onClick={handleAddItem}
                  className="flex items-center gap-2 rounded-lg bg-blue-50 px-3 py-2 text-sm font-medium text-blue-600 hover:bg-blue-100"
                >
                  <Plus size={16} />
                  Add Product
                </button>
              </div>

              {/* Order Items */}
              {loading ? (
                <p className="py-5 text-center text-sm text-slate-500">
                  Loading products...
                </p>
              ) : (
                items.map((item, index) => {
                  const product = getProduct(item.productId);

                  return (
                    <div
                      key={item.id}
                      className="space-y-4 rounded-lg border border-slate-200 bg-slate-50 p-4"
                    >
                      <div className="flex items-center justify-between">
                        <span className="text-sm font-semibold text-slate-700">
                          Item {index + 1}
                        </span>

                        <button
                          type="button"
                          disabled={items.length === 1}
                          onClick={() => handleRemoveItem(item.id)}
                          aria-label={`Remove item ${index + 1}`}
                          className="rounded-lg p-2 text-red-600 hover:bg-red-50 disabled:opacity-30"
                        >
                          <Trash2 size={17} />
                        </button>
                      </div>

                      {/* Product */}
                      <div>
                        <label className="mb-2 block text-sm font-medium text-slate-700">
                          Product
                        </label>

                        <select
                          value={item.productId}
                          onChange={(event) =>
                            handleItemChange(
                              item.id,
                              "productId",
                              event.target.value,
                            )
                          }
                          className={inputClass}
                          required
                        >
                          <option value="">Select product</option>

                          {products.map((product) => {
                            const alreadySelected = items.some(
                              (otherItem) =>
                                otherItem.id !== item.id &&
                                Number(otherItem.productId) === product.id,
                            );

                            return (
                              <option
                                key={product.id}
                                value={product.id}
                                disabled={
                                  alreadySelected || product.stockQuantity === 0
                                }
                              >
                                {product.name} - Stock: {product.stockQuantity}
                              </option>
                            );
                          })}
                        </select>

                        {product && (
                          <p className="mt-1 text-xs text-slate-500">
                            Available stock: {product.stockQuantity}
                          </p>
                        )}
                      </div>

                      <div className="grid grid-cols-2 gap-4">
                        {/* Quantity */}
                        <div>
                          <label className="mb-2 block text-sm font-medium text-slate-700">
                            Quantity
                          </label>

                          <input
                            type="number"
                            min={1}
                            step={1}
                            max={product?.stockQuantity}
                            value={item.quantity}
                            onChange={(event) =>
                              handleItemChange(
                                item.id,
                                "quantity",
                                event.target.value,
                              )
                            }
                            className={inputClass}
                            required
                          />
                        </div>

                        {/* Unit Price */}
                        <div>
                          <label className="mb-2 block text-sm font-medium text-slate-700">
                            Unit Price
                          </label>

                          <div className="rounded-lg border border-slate-200 bg-white px-3 py-2.5 text-sm">
                            {formatCurrency(product?.price || 0)}
                          </div>
                        </div>
                      </div>

                      {/* Subtotal */}
                      <div className="flex justify-between border-t border-slate-200 pt-3 text-sm">
                        <span className="text-slate-500">Subtotal</span>

                        <span className="font-semibold text-slate-900">
                          {formatCurrency(getSubtotal(item))}
                        </span>
                      </div>
                    </div>
                  );
                })
              )}
            </fieldset>

            {/* Total Amount */}
            <div className="flex items-center justify-between rounded-lg bg-blue-50 p-4">
              <span className="font-semibold text-slate-700">Total Amount</span>

              <span className="text-xl font-bold text-blue-600">
                {formatCurrency(totalAmount)}
              </span>
            </div>
          </div>

          {/* Footer */}
          <div className="flex justify-end gap-3 border-t border-slate-200 bg-white px-6 py-4">
            <button
              type="button"
              onClick={handleClose}
              disabled={isSubmitting}
              className="rounded-lg border border-slate-300 px-4 py-2.5 text-sm text-slate-700 hover:bg-slate-50 disabled:opacity-50"
            >
              Cancel
            </button>

            <button
              type="submit"
              disabled={
                loading ||
                isSubmitting ||
                products.length === 0 ||
                customers.length === 0
              }
              className="flex items-center gap-2 rounded-lg bg-blue-600 px-5 py-2.5 text-sm font-medium text-white hover:bg-blue-700 disabled:opacity-50"
            >
              {isSubmitting && (
                <LoaderCircle size={17} className="animate-spin" />
              )}

              {isSubmitting ? "Creating Order..." : "Create Order"}
            </button>
          </div>
        </form>
      </div>
    </div>
  );
}
