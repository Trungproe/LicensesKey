
document.addEventListener("DOMContentLoaded", function () {
    const btnGenKey = document.getElementById("btnGenKey");
    const btnCopyKey = document.getElementById("btnCopyKey");
    const keyInput = document.getElementById("licenseKeyInput");

    if (btnGenKey && keyInput) {
        btnGenKey.addEventListener("click", function () {
            const chars = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789";
            const sections = [5, 5, 5, 5]; // 4 nhóm 5 ký tự
            let key = sections.map(len => {
                let part = "";
                for (let i = 0; i < len; i++) {
                    part += chars.charAt(Math.floor(Math.random() * chars.length));
                }
                return part;
            }).join("-");
            keyInput.value = key;
        });
    }

    if (btnCopyKey && keyInput) {
        btnCopyKey.addEventListener("click", function () {
            const value = keyInput.value.trim();
            if (!value) {
                alert("⚠️ Không có License Key để sao chép!");
                return;
            }
            navigator.clipboard.writeText(value)
                .then(() => alert("✅ Đã sao chép License Key!"))
                .catch(() => alert("❌ Không thể sao chép!"));
        });
    }
});


function openEditModal(id) {
    $.get('/License/EditPartial/' + id, function (html) {
        $('#editModalBody').html(html);
        $('#editModalOverlay').fadeIn(150);
    }).fail(function () {
        alert('Không tải được form chỉnh sửa.');
    });
}

function closeEdit() {
    $('#editModalOverlay').fadeOut(120, function () {
        $('#editModalBody').html('');
    });
}

function saveLicenseAjax() {
    var $form = $('#editLicenseForm');
    var licenseKey = $form.find('[name="LicenseKey"]').val()?.trim();
    var hardwareId = $form.find('[name="HardwareId"]').val()?.trim();
    if (!licenseKey || !hardwareId) {
        showEditError('License Key và Hardware ID không được để trống.');
        return;
    }

    var data = $form.serialize();

    $.post('/License/SaveEdit', data)
        .done(function (res) {
            if (res && res.success) {
                $('#editModalOverlay').fadeOut(150, function () {
                    $('#editModalBody').html('');
                    location.reload();
                });
            } else {
                showEditError(res?.message || 'Lưu thất bại.');
            }
        })
        .fail(function (xhr) {
            var msg = 'Lỗi server.';
            try {
                var j = JSON.parse(xhr.responseText);
                msg = j?.message || xhr.responseText;
            } catch (e) {
                msg = xhr.responseText || msg;
            }
            showEditError(msg);
        });
}

function showEditError(message) {
    var alertHtml = '<div class="alert alert-danger alert-edit-msg alert-dismissible fade show" role="alert">'
        + escapeHtml(message)
        + '<button type="button" class="btn-close" data-bs-dismiss="alert"></button></div>';
    $('#editModalBody').find('.alert-edit-msg').remove();
    $('#editModalBody').prepend(alertHtml);
}

function escapeHtml(text) {
    return text
        .replace(/&/g, "&amp;")
        .replace(/</g, "&lt;")
        .replace(/>/g, "&gt;")
        .replace(/"/g, "&quot;")
        .replace(/'/g, "&#039;");
}

$(document).on('click', '.btn-open-edit', function () {
    var id = $(this).data('id');
    openEditModal(id);
});



const searchInput = document.getElementById('searchInput');
if (searchInput) {
    let typingTimer;
    searchInput.addEventListener('input', () => {
        clearTimeout(typingTimer);
        typingTimer = setTimeout(doSearch, 400);
    });
}

async function doSearch() {
    const keyword = document.getElementById('searchInput').value.trim();
    if (keyword === "") {
        window.location.href = '/License/Index';
        return;
    }

    const res = await fetch(`/License/Search?keyword=${encodeURIComponent(keyword)}`);
    const data = await res.json();
    const tbody = document.getElementById('licenseTableBody');

    if (!data.length) {
        tbody.innerHTML = `<tr><td colspan="12" class="text-center py-4">Không có dữ liệu</td></tr>`;
        return;
    }

    tbody.innerHTML = "";
    data.slice(0, 10).forEach((item, index) => {
        tbody.innerHTML += `
            <tr data-id="${item.id}"
                data-license-key="${item.licenseKey ?? ''}"
                data-hardware-id="${item.hardwareId ?? ''}"
                data-product-code="${item.productCode ?? ''}"
                data-customer-name="${item.customerName ?? ''}"
                data-email="${item.email ?? ''}"
                data-phone="${item.phone ?? ''}">
                <td>${index + 1}</td>
                <td>${item.orderCode ?? "N/A"}</td>
                <td>${(item.priceVnd ?? 0).toLocaleString()} ₫</td>
                <td>${item.licenseKey}</td>
                <td>${item.hardwareId ?? ""}</td>
                <td>${item.productCode ?? ""}</td>
                <td>${item.customerName ?? ""}</td>
                <td>${item.email ?? ""}</td>
                <td>${item.phone ?? ""}</td>
                <td>${new Date(item.createdAt).toLocaleString("vi-VN")}</td>
                <td><span class="badge ${item.sendMailStatus === "sent" ? "bg-success" : "bg-secondary"}">${item.sendMailStatus}</span></td>
                <td>
                    <div class="btn-group">
                        <button type="button" class="btn btn-sm btn-outline-warning btn-open-edit" data-id="${item.id}">
                            <i class="bi bi-pencil"></i>
                        </button>
                        <form method="post" action="/License/Delete" onsubmit="return confirm('Xóa license này?')" style="display:inline;">
                            <input type="hidden" name="id" value="${item.id}" />
                            <button type="submit" class="btn btn-sm btn-outline-danger"><i class="bi bi-trash"></i></button>
                        </form>
                    </div>
                </td>
            </tr>`;
    });
}



function sendMail(id) {
    if (!confirm("Gửi license key qua email cho khách hàng này?")) return;

    $.post("/License/SendMail", { id: id })
        .done(function (res) {
            if (res.success) {
                alert(res.message);
                location.reload();
            } else {
                alert("❌ " + res.message);
            }
        })
        .fail(function () {
            alert("Lỗi khi gửi yêu cầu đến server.");
        });
}

// --- Bộ lọc thống kê ---
document.addEventListener('DOMContentLoaded', function () {
    const productSelect = document.getElementById('filterProduct');
    const periodSelect = document.getElementById('filterPeriod');

    if (productSelect && periodSelect) {
        productSelect.addEventListener('change', applyFilters);
        periodSelect.addEventListener('change', applyFilters);
    }

    function applyFilters() {
        const productId = productSelect.value;
        const period = periodSelect.value;
        const url = `/License/Index?productId=${productId}&period=${period}`;
        window.location.href = url; // reload trang với query string
    }
});

