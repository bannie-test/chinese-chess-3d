// Danh mục skin lấy từ hai trang thiết kế "Cờ tướng Việt Nam" và "Bộ bài Tam Cúc".
// ground / ink là màu nền và màu chữ của từng bộ trên trang thiết kế, dùng làm màu cả màn chơi.
const chess = (id, vi, en, noteVi, noteEn, ground, ink) => ({ id, name: [vi, en], note: [noteVi, noteEn], ground, ink });
export const CHESS_SKINS = [
  chess("dong_ho", "Đông Hồ", "Dong Ho", "Tranh khắc gỗ in trên giấy điệp", "Folk woodblock print on seashell paper", "#EBAE34", "#211B18"),
  chess("go_khac", "Gỗ khắc", "Carved Wood", "Chữ Hán khắc nổi, sơn son và sơn then", "Raised characters in vermilion and black lacquer", "#23443A", "#F3E2BC"),
  chess("son_mai", "Sơn mài", "Lacquer", "Sơn then, son đỏ, vàng quỳ, vỏ trứng", "Black and vermilion lacquer, gold leaf, eggshell", "#8A2A1C", "#FBE3A6"),
  chess("trung_quoc", "Trung Quốc", "China", "Cắt giấy nhuộm màu", "Dyed paper cutting", "#FFE08A", "#A3121A"),
  chess("nhat_ban", "Nhật Bản", "Japan", "Tranh khắc gỗ ukiyo-e", "Ukiyo-e woodblock print", "#1C3F66", "#F6EAD0"),
  chess("an_do", "Ấn Độ", "India", "Tranh Madhubani", "Madhubani painting", "#F2B21F", "#3A1620"),
  chess("indonesia", "Indonesia", "Indonesia", "Rối bóng Wayang Kulit", "Wayang kulit shadow puppetry", "#3A1D12", "#F6C765"),
  chess("ai_cap", "Ai Cập", "Egypt", "Bích họa lăng mộ", "Tomb wall painting", "#1F5B8F", "#FBE9BE"),
  chess("hy_lap", "Hy Lạp", "Greece", "Bình gốm hình đen và hình đỏ", "Black-figure and red-figure pottery", "#201713", "#EE9A5B"),
  chess("la_ma", "La Mã", "Rome", "Khảm đá mosaic", "Stone mosaic", "#E8DCC2", "#4A1D1A"),
  chess("phap", "Pháp", "France", "Kính màu nhà thờ Gothic", "Gothic stained glass", "#17223F", "#F6D98A"),
  chess("thuy_dien", "Thụy Điển", "Sweden", "Tranh dân gian Dala", "Dala folk painting", "#2B5A86", "#FFF1D6"),
  chess("mexico", "Mexico", "Mexico", "Cổ thư Aztec", "Aztec codex", "#1E7F78", "#FFE9B8"),
];
const card = (id, vi, en, noteVi, noteEn) => ({ id, name: [vi, en], note: [noteVi, noteEn] });
// Thứ tự này cũng là thứ tự ô trong covers.webp (7 cột, 3 hàng).
export const CARD_SKINS = [
  card("goc", "Gốc", "Original", "Nét và màu theo đúng bản in cổ", "Lines and colours of the old printed deck"),
  card("son_mai", "Sơn mài", "Lacquer", "Nền khảm vỏ trứng, khung son và lam sẫm", "Eggshell inlay, vermilion and deep blue frames"),
  card("dong_ho", "Đông Hồ", "Dong Ho", "Khắc gỗ in màu khoáng trên giấy điệp", "Woodblock in mineral colours on seashell paper"),
  card("hang_trong", "Hàng Trống", "Hang Trong", "In nét đen, tô tay, màu vờn đậm nhạt", "Black key print, hand-shaded colour"),
  card("kim_hoang", "Kim Hoàng", "Kim Hoang", "Tranh đỏ in trên giấy hồng điều", "Prints on vermilion paper"),
  card("lang_sinh", "Làng Sình", "Sinh Village", "Ván nét mộc trên giấy dó Huế", "Plain-cut blocks on Hue dó paper"),
  card("tranh_lua", "Tranh lụa", "Silk", "Nét mảnh, màu loãng nhuộm vào thớ lụa", "Fine lines, thin colour soaked into silk"),
  card("tranh_kinh", "Tranh kính", "Glass", "Vẽ sau mặt kính, viền kim nhũ", "Reverse glass painting with gilt edges"),
  card("thuy_mac", "Thủy mặc", "Ink Wash", "Mực loang nhiều sắc độ trên giấy xuyến", "Graded ink on xuan paper"),
  card("ukiyoe", "Phù thế hội", "Ukiyo-e", "Trời chuyển sắc bokashi, lam Phổ", "Bokashi skies and Prussian blue"),
  card("minhwa", "Minhwa", "Minhwa", "Tranh dân gian Hàn Quốc ngũ sắc", "Korean folk painting in five colours"),
  card("madhubani", "Madhubani", "Madhubani", "Nét đôi, hoa văn lấp kín mọi khoảng", "Double lines, pattern in every gap"),
  card("ba_tu", "Tiểu họa Ba Tư", "Persian Miniature", "Nền dát vàng, viền lưu ly và đỏ son", "Gold ground, lapis and vermilion borders"),
  card("kinh_mau", "Kính màu Gothic", "Gothic Glass", "Mảnh kính rực sáng ghép nẹp chì đen", "Bright panes held in black lead"),
  card("an_tuong", "Ấn tượng", "Impressionist", "Vệt cọ ngắn, ánh sáng ngoài trời", "Short strokes and open-air light"),
  card("diem_hoa", "Điểm họa", "Pointillist", "Hình dựng từ hàng vạn chấm màu", "Built from thousands of colour dots"),
  card("art_nouveau", "Art Nouveau", "Art Nouveau", "Đường cong mềm, vầng hào quang", "Whiplash curves and haloes"),
  card("lap_the", "Lập thể", "Cubist", "Nhiều mặt phẳng, gam nâu đất và xám", "Split planes in earth and grey"),
  card("de_stijl", "De Stijl", "De Stijl", "Đỏ, lam, vàng trong lưới kẻ đậm", "Red, blue and yellow in a bold grid"),
  card("pop_art", "Pop Art", "Pop Art", "Chấm Ben-Day, nét truyện tranh dày", "Ben-Day dots and comic outlines"),
  card("phang", "Phẳng hiện đại", "Modern Flat", "Minh hoạ mới, dễ đọc ở cỡ nhỏ", "New drawings that read well small"),
];
export const asset = (path) => new URL("../assets/" + path, import.meta.url).href;
export const byId = (list, id) => list.find((s) => s.id === id) || list[0];
