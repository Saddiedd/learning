


# ===ОПЕРАЦИИ С КОНТУРАМИ===

class ContoursService:

    def __init__(self, deps, arc_service, img_service):
        self.d = deps
        self.arc_service = arc_service
        self.img_service = img_service

    def find_contours(self, img_bin):
        cv2 = self.d.cv2
        np = self.d.np
        arcs_separating = self.arc_service.arcs_separating
        show_img = self.img_service.show_img

        contours_img = np.zeros((1024, 1024))
        img_bin = 1 - img_bin # сv2 работает с белым на черном
        # на вход изображение, иерархия вложенности контуров, все пиксели контура
        # на выход координаты контуров и их иерархия(кто внутри кого;)
        contours, hierarchy = cv2.findContours(img_bin, cv2.RETR_TREE, cv2.CHAIN_APPROX_NONE)
        corners, shit = cv2.findContours(img_bin, cv2.RETR_TREE, cv2.CHAIN_APPROX_SIMPLE)
        cv2.drawContours(contours_img, contours, -1, 255, 1)

        #print(corners)
        #Удаляем углы, которые расположены между крайних углов в диагональных прямых
        corners = list(corners)
        for i in range (len(corners)):
            # Используй approxPolyDP с правильным epsilon
            epsilon = 1.0  # порог упрощения (экспериментируй с этим значением)
            corners[i] = corners[i].reshape(-1, 2)
            corners[i] = cv2.approxPolyDP(corners[i], epsilon, False)
            corners[i] = corners[i].reshape(-1, 2)

        corners = list(corners)
        corners.append(corners[0])
        segments = []
        for i in range(len(corners)):
            corners[i] = corners[i].reshape(-1, 2)
            corners[i] = np.vstack([corners[i], corners[i][0]])
            segments.append(self.split_by_angles(corners[i]))
        #print(segments)

        #Первая проверка сегментов, которая:
        # 1) определяет все прямые линии line
        # 2) Определяет все дуги arc
        named_segments = []
        for i in range(len(segments)):
            contour_segments = segments[i]
            #print(contour_segments)
            segments1 = []
            for j in range (len(contour_segments)):
                if len(contour_segments[j]) == 2:
                    s1 = list(contour_segments[j])
                    s1.append("line")

                else:
                    s1 = list(contour_segments[j])
                    s1.append("arc")
                segments1.append(s1)
            named_segments.append(segments1)
        print("________________________")
        print(named_segments[0])
        print("________________________")



        # Третья проверка сегментов, которая:
        # 1) Разделяет дуги на множество дуг, описывающихся 1 окружностью
        # 2) Превращает запись координат дуг в ((х-центра, у-центра), радиус, (х1,у1), (х2,у2))

        fixed_segments = []
        for contour in named_segments:
            arcs = []
            for segment in contour:
                if segment[-1] == 'line':
                    fixed_segments.append(segment)
                if segment[-1] == 'arc':
                    arcs.append(segment)
            arcs = arcs_separating(arcs)
            fixed_segments.append(arcs)
            #print(arcs)
        print("________________________")
        print(fixed_segments)
        print("________________________")
        show_img(contours_img)

        return named_segments, contours,corners, hierarchy, contours_img

    def split_by_angles(self, points, angle_threshold=30, max_len_of_arc_straight_line = 45):
        np = self.d.np

        segments = []
        current_segment = [points[0]]

        for i in range(1, len(points) - 1):
            # Три последовательные точки
            a, b, c = points[i - 1], points[i], points[i + 1]

            # Векторы ab и bc
            ab = b - a
            bc = c - b
            length_ab = np.linalg.norm(ab)  # Длина отрезка ab
            length_bc = np.linalg.norm(bc)  # Длина отрезка bc

            # Угол между векторами
            angle = np.degrees(np.arccos(
                np.dot(ab, bc) / (np.linalg.norm(ab) * np.linalg.norm(bc))
            ))

            # Если угол резкий - разбиваем сегмент
            if angle < (180 - angle_threshold) and angle > angle_threshold:
                current_segment.append(b)
                segments.append(np.array(current_segment))
                current_segment = [b]
            else:
                if (length_ab > max_len_of_arc_straight_line or length_bc > max_len_of_arc_straight_line):
                    current_segment.append(b)
                    segments.append(np.array(current_segment))
                    current_segment = [b]
                else:
                    current_segment.append(b)

        # Добавляем последний сегмент
        current_segment.append(points[-1])
        segments.append(np.array(current_segment))



        return segments
# ============================