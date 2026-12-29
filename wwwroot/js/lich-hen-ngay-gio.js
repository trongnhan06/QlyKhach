export function docNgayGio(ngayBatDau, gioBatDau, ngayKetThuc, gioKetThuc) {
    return [ngayBatDau, gioBatDau, ngayKetThuc, gioKetThuc]
        .map(input => input.value);
}
