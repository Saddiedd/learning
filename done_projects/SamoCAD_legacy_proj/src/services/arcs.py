



#=== дуги ===

class ArcsSerivce:

    def __init__(self, deps):
        self.d = deps

    def arcs_separating(self, arcs):
        result_arcs = []
        need_to_filter_arcs = []
        print("len =", len(arcs))
        for i in range(len(arcs)):
            segment = arcs[i][:-1]
            print("arc = ",arcs[i])
            if (len(segment)) > 2:
                cicle_params, part1, part2, part3 = self.fit_circle_ransac_segmented(segment)
                print("FIT = ", self.fit_circle_ransac_segmented(segment))
            else:
                #print(segment)
                return []
            if part2 and len(part2) > 0:
                result_arcs.append([cicle_params, part2,'arc'])
            if part1 and len(part1) > 0:
                part1.append('arc')
                need_to_filter_arcs.append(part1)
            if part3 and len(part3) > 0:
                part3.append('arc')
                need_to_filter_arcs.append(part3)
        if need_to_filter_arcs and len(need_to_filter_arcs) > 0:
            print(result_arcs)
            print(need_to_filter_arcs)
            print("")
            result_arcs = result_arcs + self.arcs_separating(need_to_filter_arcs)
        return result_arcs

    def fit_circle_ransac_segmented(self, points, max_trials=100, residual_threshold=1.0, min_samples=3):
        """
        Находит наилучшую окружность для точек используя RANSAC
        Возвращает точки в формате: до inliers, inliers, после inliers

        Parameters:
        - points: массив точек [[x1,y1], [x2,y2], ...]

        Returns:
        - circle_params: (center_x, center_y, radius) или None
        - before_inliers: точки ДО сегмента inliers
        - inlier_points: точки, подходящие под модель (inliers)
        - after_inliers: точки ПОСЛЕ сегмента inliers
        """
        np = self.d.np
        ransac = self.d.ransac
        CircleModel = self.d.CircleModel

        # Преобразуем точки в numpy array
        points_array = np.array(points, dtype=np.float32)

        if len(points_array) < min_samples:
            #print(f"Недостаточно точек: {len(points_array)} < {min_samples}")
            return None, points_array.tolist(), [], []

        try:
            # Используем RANSAC для поиска окружности
            model, inliers_mask = (
                ransac(
                points_array,
                CircleModel,
                min_samples=min_samples,
                residual_threshold=residual_threshold,
                max_trials=max_trials
            ))

            if model is None:
                #print("Не удалось найти подходящую окружность")
                return None, points_array.tolist(), [], []

            # Извлекаем параметры окружности
            center_x, center_y, radius = model.params

            # Находим индексы inliers в исходном массиве
            inlier_indices = np.where(inliers_mask)[0]

            if len(inlier_indices) == 0:
                return None, points_array.tolist(), [], []

            # Находим непрерывный сегмент inliers
            start_idx = inlier_indices[0]
            end_idx = inlier_indices[-1]

            # Разделяем точки на сегменты
            before_inliers = points_array[:start_idx+1].tolist()  # Точки ДО inliers
            inlier_points = points_array[start_idx:end_idx + 1].tolist()  # Непрерывные inliers
            after_inliers = points_array[end_idx:].tolist()  # Точки ПОСЛЕ inliers

            if len(before_inliers) == 1:
                before_inliers = []
            elif len(before_inliers) == 2:
                before_inliers = points_array[:start_idx + 2].tolist()

            if len(inlier_points) == 1:
                inlier_points = []

            if len(after_inliers) == 1:
                after_inliers = []
            elif len(after_inliers) == 2:
                after_inliers = points_array[end_idx-1:].tolist()

            circle_params = (center_x, center_y, radius)

            #print(f"Найдена окружность: центр ({center_x:.2f}, {center_y:.2f}), радиус {radius:.2f}")
            #print(f"Сегменты: до={len(before_inliers)}, inliers={len(inlier_points)}, после={len(after_inliers)}")

            return circle_params, before_inliers, inlier_points, after_inliers

        except Exception as e:
            #print(f"Ошибка при выполнении RANSAC: {e}")
            return None, points_array.tolist(), [], []
#============
