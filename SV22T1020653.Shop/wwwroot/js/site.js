/**
 * --- 1. XỬ LÝ ĐIỀU HƯỚNG TÀI KHOẢN ---
 * (Thay vì mở Modal, ta chuyển hướng người dùng sang trang chuyên biệt)
 */
function showLogin() {
    window.location.href = "/Account/Login";
}

function showRegister() {
    window.location.href = "/Account/Register";
}

/**
 * --- 2. XỬ LÝ TÌM KIẾM SẢN PHẨM (AJAX) ---
 */
async function doSearch(page) {
    const form = document.querySelector("#formSearch");
    if (!form) return;

    const targetDiv = document.getElementById(form.getAttribute("data-target"));
    const url = form.getAttribute("action");
    const formData = new FormData(form);

    // Xóa dấu chấm trong tiền tệ trước khi gửi lên server
    const cleanMoney = (val) => (val ? val.toString().replace(/\./g, '') : "");

    const params = new URLSearchParams();
    params.append("Page", page);
    params.append("CategoryID", formData.get("CategoryID") || "0");
    params.append("SearchValue", formData.get("SearchValue") || "");
    params.append("MinPrice", cleanMoney(formData.get("MinPrice")));
    params.append("MaxPrice", cleanMoney(formData.get("MaxPrice")));

    try {
        const response = await fetch(url, {
            method: 'POST',
            headers: { 'Content-Type': 'application/x-www-form-urlencoded' },
            body: params.toString()
        });
        const html = await response.text();
        if (targetDiv) targetDiv.innerHTML = html;
    } catch (error) {
        console.error("Lỗi tìm kiếm:", error);
    }
}

/**
 * --- 3. XỬ LÝ GIỎ HÀNG (TÍNH TOÁN & CẬP NHẬT) ---
 */
function calculateCartTotal() {
    let total = 0;
    let count = 0;
    const grandTotalSpan = document.getElementById('grandTotal');
    const selectedCountSpan = document.getElementById('selectedCount');
    const btnCheckout = document.getElementById('btnCheckout');

    document.querySelectorAll('.cart-item-row').forEach(row => {
        const checkbox = row.querySelector('.item-checkbox');
        if (checkbox && checkbox.checked) {
            const price = parseFloat(row.getAttribute('data-price')) || 0;
            const qtyInput = row.querySelector('.input-qty');
            const qty = parseInt(qtyInput.value) || 0;
            total += price * qty;
            count++;
        }
    });

    if (grandTotalSpan) grandTotalSpan.innerText = total.toLocaleString('vi-VN') + 'đ';
    if (selectedCountSpan) selectedCountSpan.innerText = count;

    if (btnCheckout) {
        btnCheckout.disabled = (count === 0);
        btnCheckout.style.opacity = (count === 0) ? "0.5" : "1";
    }
}

async function addToCartWithQty(productId) {
    const input = document.getElementById(`qty_${productId}`);
    const quantity = input ? parseInt(input.value) : 1;

    try {
        const response = await fetch('/Cart/AddToCart', {
            method: 'POST',
            headers: { 'Content-Type': 'application/x-www-form-urlencoded' },
            body: new URLSearchParams({ id: productId, quantity: quantity })
        });
        const result = await response.json();

        if (result.success) {
            const cartBadge = document.querySelector('.badge-cart');
            if (cartBadge) {
                cartBadge.innerText = result.totalCount;
                cartBadge.classList.remove('d-none');
            }
            Swal.fire({ toast: true, position: 'top-end', icon: 'success', title: 'Đã thêm vào giỏ!', showConfirmButton: false, timer: 1500 });
        } else {
            // Nếu chưa đăng nhập, chuyển hướng đến trang Login thay vì hiện Alert
            window.location.href = "/Account/Login";
        }
    } catch (error) { console.error(error); }
}

async function updateCartQty(id, delta) {
    const input = document.getElementById(`cart_qty_${id}`);
    if (!input) return;

    let newQty = (parseInt(input.value) || 1) + delta;

    if (newQty <= 0) {
        confirmDelete(id);
        return;
    }

    try {
        const response = await fetch('/Cart/UpdateQuantity', {
            method: 'POST',
            body: new URLSearchParams({ id: id, quantity: newQty })
        });
        const result = await response.json();

        if (result.success) {
            input.value = newQty;
            const row = document.querySelector(`.cart-item-row[data-id="${id}"]`);
            if (row) {
                const price = parseFloat(row.getAttribute('data-price'));
                const itemTotal = row.querySelector('.item-total');
                if (itemTotal) itemTotal.innerText = (price * newQty).toLocaleString('vi-VN') + 'đ';
            }
            calculateCartTotal();
            const badge = document.querySelector('.badge-cart');
            if (badge) badge.innerText = result.totalCount || "";
        }
    } catch (e) { console.error(e); }
}

function confirmDelete(id) {
    Swal.fire({
        title: 'Xóa sản phẩm?',
        text: "Bạn có chắc chắn muốn xóa sản phẩm này khỏi giỏ hàng?",
        icon: 'warning',
        showCancelButton: true,
        confirmButtonColor: '#ee4d2d',
        confirmButtonText: 'Xóa',
        cancelButtonText: 'Hủy'
    }).then((result) => {
        if (result.isConfirmed) {
            window.location.href = "/Cart/Remove/" + id;
        }
    });
}

/**
 * --- 4. KHỞI TẠO KHI LOAD TRANG ---
 */
document.addEventListener('DOMContentLoaded', () => {
    // 1. Tự động tìm kiếm nếu đang ở trang sản phẩm
    if (document.querySelector("#formSearch")) doSearch(1);

    // 2. Định dạng tiền tệ khi nhập (1000 -> 1.000)
    const formatNumber = (n) => n.replace(/\D/g, "").replace(/\B(?=(\d{3})+(?!\d))/g, ".");
    document.addEventListener('input', (e) => {
        if (e.target.classList.contains('money-input')) {
            e.target.value = formatNumber(e.target.value);
        }
    });

    // 3. Xử lý chọn tất cả trong giỏ hàng
    const selectAll = document.getElementById('selectAll');
    const selectAllBottom = document.getElementById('selectAllBottom');
    const itemCheckboxes = document.querySelectorAll('.item-checkbox');

    const syncSelectAll = (checked) => {
        itemCheckboxes.forEach(cb => cb.checked = checked);
        if (selectAll) selectAll.checked = checked;
        if (selectAllBottom) selectAllBottom.checked = checked;
        calculateCartTotal();
    };

    if (selectAll) selectAll.addEventListener('change', (e) => syncSelectAll(e.target.checked));
    if (selectAllBottom) selectAllBottom.addEventListener('change', (e) => syncSelectAll(e.target.checked));

    itemCheckboxes.forEach(cb => {
        cb.addEventListener('change', () => {
            const allChecked = Array.from(itemCheckboxes).every(c => c.checked);
            if (selectAll) selectAll.checked = allChecked;
            if (selectAllBottom) selectAllBottom.checked = allChecked;
            calculateCartTotal();
        });
    });

    // 4. Tính toán giỏ hàng lần đầu
    if (document.querySelector('.cart-item-row')) calculateCartTotal();
});