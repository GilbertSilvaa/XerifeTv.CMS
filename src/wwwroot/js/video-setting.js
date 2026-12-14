(function (global, $) {
    if (!global) return;

    function uploadSubtitleFile(fileInputId, subtitleInputId, btnId) {
        const fileInput = document.getElementById(fileInputId);
        if (!fileInput || !fileInput.files || !fileInput.files[0]) return;

        const file = fileInput.files[0];
        const formData = new FormData();
        formData.append('file', file);

        const $btn = $(`#${btnId}`);
        $btn.attr('disabled', 'true');
        $('.loading-global .label').text('Processando upload, por favor aguarde...');
        $('.loading-global').show();

        fetch('/StorageFiles/UploadFile', {
            method: 'POST',
            body: formData
        })
            .then(response => response.json())
            .then(({ isSuccess, data }) => {
                if (isSuccess) $(`#${subtitleInputId}`).val(data);
            })
            .finally(() => {
                $btn.removeAttr('disabled');
                $('.loading-global').hide();
            });
    }

    function isVideoDeliverySectionVisible(prefix) {
        const $deliverySection = $(`#${prefix}_video-delivery-section`);
        return $deliverySection.length > 0 && !$deliverySection.hasClass('d-none');
    }

    function updateVideoTestButtonState(prefix) {
        const $btn = $(`#${prefix}_btn_test_video`);
        if ($btn.length === 0) return;

        let isValid = false;
        if (isVideoDeliverySectionVisible(prefix)) {
            isValid = $(`#${prefix}_mediaDeliveryProfileId`).val() && $(`#${prefix}_mediaRoute`).val();
        } else {
            isValid = $(`#${prefix}_videoUrl`).val() && $(`#${prefix}_videoStreamFormat`).val();
        }

        $btn.prop('disabled', !isValid);
    }

    function setupVideoTestButton(prefix) {
        const btn = document.getElementById(`${prefix}_btn_test_video`);
        if (!btn) return;

        if (btn._vsTestClickHandler) {
            btn.removeEventListener('click', btn._vsTestClickHandler, true);
        }

        btn._vsTestClickHandler = function () {
            let resolverUrl = null;

            if (isVideoDeliverySectionVisible(prefix)) {
                const mediaDeliveryProfileId = $(`#${prefix}_mediaDeliveryProfileId`).val();
                const mediaRoute = $(`#${prefix}_mediaRoute`).val();

                if (mediaDeliveryProfileId && mediaRoute) {
                    resolverUrl = `/MediaDeliveryProfiles/ResolveUrl?mediaDeliveryProfileId=${encodeURIComponent(mediaDeliveryProfileId)}&mediaPath=${encodeURIComponent(mediaRoute)}`;
                }
            } else {
                const videoUrl = $(`#${prefix}_videoUrl`).val();
                const videoStreamFormat = $(`#${prefix}_videoStreamFormat`).val();

                if (videoUrl && videoStreamFormat) {
                    resolverUrl = `/MediaDeliveryProfiles/ResolveUrlFixed?urlFixed=${encodeURIComponent(videoUrl)}&streamFormat=${encodeURIComponent(videoStreamFormat)}`;
                }
            }

            if (!resolverUrl) return;

            btn.setAttribute('data-bs-video-resolver', resolverUrl);

            const $subtitleInput = $(`#${prefix}_videoSubtitle`);
            if ($subtitleInput.length > 0) {
                const subtitle = $subtitleInput.val();
                if (subtitle) {
                    btn.setAttribute('data-bs-video-subtitle', subtitle);
                } else {
                    btn.removeAttribute('data-bs-video-subtitle');
                }
            }

            const modalEl = document.getElementById('videoModal');
            if (modalEl && typeof bootstrap !== 'undefined' && bootstrap.Modal) {
                bootstrap.Modal.getOrCreateInstance(modalEl).show(btn);
            }
        };

        btn.addEventListener('click', btn._vsTestClickHandler, true);
    }

    function initVideoSetting(prefix) {
        if (!window.jQuery) {
            setTimeout(() => initVideoSetting(prefix), 50);
            return;
        }

        const $ = window.jQuery;
        const $videoUrl = $(`#${prefix}_videoUrl`);
        if ($videoUrl.length === 0) return;

        const $form = $videoUrl.closest('form');

        $(`#${prefix}_btn_subtitle_file`).off(`click.vs`).on('click.vs', function () {
            $(`#${prefix}_subtitle_file`).click();
        });

        $(`#${prefix}_subtitle_file`).off(`change.vs`).on('change.vs', function () {
            uploadSubtitleFile(`${prefix}_subtitle_file`, `${prefix}_videoSubtitle`, `${prefix}_btn_subtitle_file`);
        });

        $(`#${prefix}_videoSourceType`).off(`change.vs_${prefix}`).on(`change.vs_${prefix}`, function () {
            const $this = $(this);
            const $thisForm = $this.closest('form');
            if ($thisForm.find(`#${prefix}_videoUrl`).length === 0) return;

            const value = $this.val();
            if (value === 'delivery') {
                $(`#${prefix}_video-direct-section`).addClass('d-none');
                $(`#${prefix}_video-delivery-section`).removeClass('d-none');

                $(`#${prefix}_videoUrl`).val('');
                $(`#${prefix}_videoStreamFormat`).val('');

                $(`#${prefix}_mediaDeliveryProfileId`).prop('required', true);
                $(`#${prefix}_mediaRoute`).prop('required', true);
                $(`#${prefix}_videoUrl`).prop('required', false);
                $(`#${prefix}_videoStreamFormat`).prop('required', false);
            } else {
                $(`#${prefix}_video-direct-section`).removeClass('d-none');
                $(`#${prefix}_video-delivery-section`).addClass('d-none');

                $(`#${prefix}_mediaDeliveryProfileId`).val('');
                $(`#${prefix}_mediaRoute`).val('');

                $(`#${prefix}_videoUrl`).prop('required', true);
                $(`#${prefix}_videoStreamFormat`).prop('required', true);
                $(`#${prefix}_mediaDeliveryProfileId`).prop('required', false);
                $(`#${prefix}_mediaRoute`).prop('required', false);
            }

            updateVideoTestButtonState(prefix);
        });

        setupVideoTestButton(prefix);
        updateVideoTestButtonState(prefix);

        [`#${prefix}_videoUrl`, `#${prefix}_videoStreamFormat`, `#${prefix}_mediaDeliveryProfileId`, `#${prefix}_mediaRoute`].forEach(function (selector) {
            const $input = $(selector);
            if ($input.length > 0) {
                $input.on('input.vs change.vs', function () {
                    updateVideoTestButtonState(prefix);
                });
            }
        });
    }

    global.initVideoSetting = initVideoSetting;

})(window, window.jQuery);
