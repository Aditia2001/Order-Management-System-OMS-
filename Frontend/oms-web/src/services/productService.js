import axiosInstance from "../api/axiosInstance";

const productService = {
  async getAll() {
    const response = await axiosInstance.get("/products");
    return response.data.data;
  },

  async getById(id) {
    const response = await axiosInstance.get(`/products/${id}`);
    return response.data.data;
  },
};

export default productService;
